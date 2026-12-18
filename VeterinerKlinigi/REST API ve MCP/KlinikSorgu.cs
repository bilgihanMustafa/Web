using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Entegrasyon;

public sealed record AsiBilgiDto(string AsiAdi, DateOnly UygulamaTarihi, DateOnly? SonrakiDozTarihi);
public sealed record AsiTakvimDto(int HayvanId, string Ad, List<AsiBilgiDto> Gecmis,
    List<AsiBilgiDto> Yaklasan);
public sealed record VeterinerBilgiDto(int Id, string AdSoyad, string Uzmanlik);
public sealed record HizmetRaporDto(int HizmetId, string Hizmet, int ToplamRandevu,
    int Tamamlanan, decimal CiroTL);

public sealed class KlinikSorgu(ApplicationDbContext db, AsiService asilar, RandevuService randevular)
{
    public Task<List<HayvanSecenek>> Hayvanlar(ClaimsPrincipal user) =>
        asilar.ErisilebilirHayvanlar(user).AsNoTracking().OrderBy(h => h.Ad)
            .Select(h => new HayvanSecenek(h.Id, h.Ad, h.Tur)).ToListAsync();

    public Task<List<HizmetSecenek>> Hizmetler() =>
        db.Hizmetler.AsNoTracking().OrderBy(h => h.Ad)
            .Select(h => new HizmetSecenek(h.Id, h.Ad, h.SureDakika, h.Ucret)).ToListAsync();

    public Task<List<VeterinerBilgiDto>> Veterinerler(int? hizmetId)
    {
        var liste = db.Veterinerler.AsNoTracking();
        if (hizmetId.HasValue)
            liste = liste.Where(v => db.VeterinerHizmetleri.Any(k =>
                k.VeterinerId == v.Id && k.HizmetId == hizmetId.Value));
        return liste.OrderBy(v => v.AdSoyad)
            .Select(v => new VeterinerBilgiDto(v.Id, v.AdSoyad, v.Uzmanlik)).ToListAsync();
    }

    public async Task<AsiTakvimDto?> Takvim(ClaimsPrincipal user, int hayvanId)
    {
        var hayvan = await asilar.ErisilebilirHayvanlar(user).AsNoTracking()
            .Where(h => h.Id == hayvanId).Select(h => new { h.Id, h.Ad }).SingleOrDefaultAsync();
        if (hayvan == null) return null;
        var bugun = DateOnly.FromDateTime(RandevuService.Simdi);
        var kayitlar = await asilar.TakvimAsync(hayvanId, user);
        var gecmis = kayitlar.Select(a =>
            new AsiBilgiDto(a.AsiAdi, a.UygulamaTarihi, a.SonrakiDozTarihi)).ToList();
        var yaklasan = gecmis.Where(a => a.SonrakiDozTarihi >= bugun)
            .OrderBy(a => a.SonrakiDozTarihi).ToList();
        return new(hayvan.Id, hayvan.Ad, gecmis, yaklasan);
    }

    public async Task<List<HizmetRaporDto>> Rapor(ClaimsPrincipal user, DateOnly? bas, DateOnly? son)
    {
        var liste = randevular.Gorunenler(user).AsNoTracking();
        if (bas.HasValue)
        {
            var ilk = bas.Value.ToDateTime(TimeOnly.MinValue);
            liste = liste.Where(r => r.Baslangic >= ilk);
        }
        if (son.HasValue)
        {
            var bitis = son.Value.ToDateTime(TimeOnly.MaxValue);
            liste = liste.Where(r => r.Baslangic <= bitis);
        }
        var satirlar = await liste.Select(r => new
            { r.HizmetId, Ad = r.Hizmet!.Ad, r.Durum, r.Ucret }).ToListAsync();
        // Ücreti randevu anındaki decimal değerlerden topla.
        return satirlar.GroupBy(r => new { r.HizmetId, r.Ad })
            .Select(g => new HizmetRaporDto(g.Key.HizmetId, g.Key.Ad, g.Count(),
                g.Count(x => x.Durum == RandevuDurumu.Tamamlandi),
                g.Where(x => x.Durum == RandevuDurumu.Tamamlandi).Sum(x => x.Ucret)))
            .OrderBy(x => x.Hizmet).ToList();
    }
}
