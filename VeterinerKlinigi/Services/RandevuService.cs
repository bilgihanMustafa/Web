using System.Globalization;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services;

// Baslangic ve Bitis Türkiye'deki kliniğin yerel saatleridir.
// OlusturmaTarihiUtc ise önceki modelde olduğu gibi UTC olarak saklanır.
public sealed class RandevuService(ApplicationDbContext db)
{
    public static DateTime Simdi => DateTime.SpecifyKind(
        DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(3)).DateTime,
        DateTimeKind.Unspecified);

    private static string? Kimlik(ClaimsPrincipal user) =>
        user.Identity?.IsAuthenticated == true
            ? user.FindFirstValue(ClaimTypes.NameIdentifier) : null;

    public IQueryable<Randevu> Gorunenler(ClaimsPrincipal user)
    {
        var uid = Kimlik(user);
        var tum = db.Randevular.AsQueryable();
        if (uid == null) return tum.Where(r => false);
        if (user.IsInRole("Admin")) return tum;
        if (user.IsInRole("Veteriner"))
            return tum.Where(r => r.Veteriner!.KullaniciId == uid);
        if (user.IsInRole("Uye"))
            return tum.Where(r => r.EvcilHayvan!.SahipId == uid);
        return tum.Where(r => false);
    }

    private IQueryable<Randevu> Benim(ClaimsPrincipal user)
    {
        var uid = Kimlik(user);
        return Gorunenler(user).Where(r => r.EvcilHayvan!.SahipId == uid);
    }

    public async Task<bool> FormuDoldur(ClaimsPrincipal user, RandevuFormModel form, bool ilkAcilis)
    {
        var uid = Kimlik(user);
        if (uid == null || !user.IsInRole("Uye")) return false;
        if (form.Id > 0)
        {
            var r = await Benim(user).AsNoTracking().FirstOrDefaultAsync(x => x.Id == form.Id);
            if (r == null || r.Durum != RandevuDurumu.Bekliyor || r.Baslangic <= Simdi)
                return false;
            if (ilkAcilis)
            {
                form.EvcilHayvanId = r.EvcilHayvanId;
                form.HizmetId = r.HizmetId;
                form.VeterinerId = r.VeterinerId;
                form.Tarih = DateOnly.FromDateTime(r.Baslangic);
                form.Saat = TimeOnly.FromDateTime(r.Baslangic);
            }
        }
        form.Hayvanlar = await db.EvcilHayvanlar.Where(h => h.SahipId == uid)
            .OrderBy(h => h.Ad).Select(h => new HayvanSecenek(h.Id, h.Ad, h.Tur)).ToListAsync();
        form.Hizmetler = await db.Hizmetler.OrderBy(h => h.Ad)
            .Select(h => new HizmetSecenek(h.Id, h.Ad, h.SureDakika, h.Ucret)).ToListAsync();
        return true;
    }

    // Bir gün için uygun hekim ve saatleri hesaplar. Aynı metot kayıttan hemen önce tekrar çalışır.
    // null: kaynak yok veya kullanıcıya ait değil. Boş liste: o gün uygun zaman yok.
    public async Task<List<HekimSaatDto>?> UygunSaatlerAsync(
        ClaimsPrincipal user, int hayvanId, int hizmetId, DateOnly tarih, int haricId = 0)
    {
        var uid = Kimlik(user);
        if (uid == null || !user.IsInRole("Uye") || haricId < 0) return null;
        if (!await db.EvcilHayvanlar.AnyAsync(h => h.Id == hayvanId && h.SahipId == uid))
            return null;
        var simdi = Simdi;
        if (haricId != 0 && !await Benim(user).AnyAsync(r => r.Id == haricId &&
            r.Durum == RandevuDurumu.Bekliyor && r.Baslangic > simdi)) return null;

        var sure = await db.Hizmetler.Where(h => h.Id == hizmetId)
            .Select(h => (int?)h.SureDakika).SingleOrDefaultAsync();
        if (sure is null or < 1 or > 1440) return null;
        if (tarih < DateOnly.FromDateTime(simdi) || tarih == DateOnly.MaxValue) return new();
        var gun = tarih.DayOfWeek;
        var bas = tarih.ToDateTime(TimeOnly.MinValue);
        var son = bas.AddDays(1);

        var klinik = await db.KlinikCalismaSaatleri.AsNoTracking()
            .Where(k => k.Gun == gun).ToListAsync();
        var hekimler = await db.Veterinerler.Where(v =>
            db.VeterinerHizmetleri.Any(x => x.VeterinerId == v.Id && x.HizmetId == hizmetId))
            .OrderBy(v => v.AdSoyad).Select(v => new { v.Id, v.AdSoyad }).ToListAsync();
        var vardiyalar = await db.Musaitlikler.AsNoTracking().Where(m => m.Gun == gun).ToListAsync();
        var dolu = await db.Randevular.AsNoTracking().Where(r =>
            r.Id != haricId && r.Baslangic < son && r.Bitis > bas &&
            (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi))
            .Select(r => new { r.VeterinerId, r.EvcilHayvanId, r.Baslangic, r.Bitis }).ToListAsync();

        var sonuc = new List<HekimSaatDto>();
        foreach (var hekim in hekimler)
        {
            var saatler = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var v in vardiyalar.Where(m => m.VeterinerId == hekim.Id))
            foreach (var k in klinik)
            {
                var ilk = v.BaslangicSaati > k.AcilisSaati ? v.BaslangicSaati : k.AcilisSaati;
                var sonSaat = v.BitisSaati < k.KapanisSaati ? v.BitisSaati : k.KapanisSaati;
                var kapanis = tarih.ToDateTime(sonSaat);
                for (var t = tarih.ToDateTime(new TimeOnly(ilk.Hour, ilk.Minute));
                     t.AddMinutes(sure.Value) <= kapanis; t = t.AddMinutes(15))
                {
                    if (t <= simdi || t < tarih.ToDateTime(ilk)) continue;
                    var bitis = t.AddMinutes(sure.Value);
                    // Sınırda bitişen iki randevu çakışmaz.
                    bool cakisma = dolu.Any(r =>
                        (r.VeterinerId == hekim.Id || r.EvcilHayvanId == hayvanId) &&
                        t < r.Bitis && bitis > r.Baslangic);
                    if (!cakisma) saatler.Add(t.ToString("HH:mm", CultureInfo.InvariantCulture));
                }
            }
            if (saatler.Count > 0)
                sonuc.Add(new HekimSaatDto(hekim.Id, hekim.AdSoyad, saatler.ToList()));
        }
        return sonuc;
    }

    public async Task<RandevuSonuc> KaydetAsync(ClaimsPrincipal user, RandevuFormModel f)
    {
        if (!user.IsInRole("Uye") || Kimlik(user) == null || f.Id < 0) return RandevuSonuc.Yok();
        if (f.EvcilHayvanId is not int hayvan || f.HizmetId is not int hizmet ||
            f.VeterinerId is not int hekim || f.Tarih is not DateOnly gun || f.Saat is not TimeOnly saat)
            return RandevuSonuc.Ret("Tüm alanları doldurun.");

        // SQLite işleminde uygunluğu yeniden kontrol edip kaydı tek işlemde tamamla.
        await using var tx = await db.Database.BeginTransactionAsync();
        Randevu r;
        if (f.Id == 0) r = new Randevu();
        else
        {
            var eski = await Benim(user).FirstOrDefaultAsync(x => x.Id == f.Id);
            if (eski == null) return RandevuSonuc.Yok();
            if (eski.Durum != RandevuDurumu.Bekliyor || eski.Baslangic <= Simdi)
                return RandevuSonuc.Ret("Yalnızca gelecekteki bekleyen randevu değiştirilebilir.");
            r = eski;
        }
        var uygun = await UygunSaatlerAsync(user, hayvan, hizmet, gun, f.Id);
        if (uygun == null) return RandevuSonuc.Yok();
        var metin = saat.ToString("HH:mm", CultureInfo.InvariantCulture);
        if (saat.Ticks % TimeSpan.TicksPerMinute != 0 ||
            !uygun.Any(v => v.VeterinerId == hekim && v.Saatler.Contains(metin)))
            return RandevuSonuc.Ret("Saat dolu veya çalışma saatleri dışında. Listeden başka bir saat seçin.");

        var h = await db.Hizmetler.AsNoTracking().SingleAsync(x => x.Id == hizmet);
        r.EvcilHayvanId = hayvan;
        r.HizmetId = hizmet;
        r.VeterinerId = hekim;
        r.Baslangic = gun.ToDateTime(saat);
        r.SureDakika = h.SureDakika;
        r.Ucret = h.Ucret;
        r.Bitis = r.Baslangic.AddMinutes(r.SureDakika);
        r.Durum = RandevuDurumu.Bekliyor;
        if (f.Id == 0) db.Randevular.Add(r);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return new RandevuSonuc(r.Id, null);
    }

    public async Task<RandevuSonuc> IslemAsync(ClaimsPrincipal user, int id,
        string islem, string? notMetni = null)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var r = await Gorunenler(user).FirstOrDefaultAsync(x => x.Id == id);
        if (r == null) return RandevuSonuc.Yok();
        var uid = Kimlik(user);
        bool ilgiliHekim = user.IsInRole("Veteriner") &&
            await db.Veterinerler.AnyAsync(v => v.Id == r.VeterinerId && v.KullaniciId == uid);
        bool sahibi = user.IsInRole("Uye") &&
            await db.EvcilHayvanlar.AnyAsync(h => h.Id == r.EvcilHayvanId && h.SahipId == uid);
        bool admin = user.IsInRole("Admin");
        var simdi = Simdi;
        switch (islem)
        {
            case "onayla":
            case "reddet":
                if (!admin && !ilgiliHekim) return RandevuSonuc.Yok();
                if (r.Durum != RandevuDurumu.Bekliyor)
                    return RandevuSonuc.Ret("Bu randevu zaten değerlendirilmiş.");
                if (islem == "onayla")
                {
                    if (r.Baslangic <= simdi) return RandevuSonuc.Ret("Başlangıç saati geçti.");
                    var gun = r.Baslangic.DayOfWeek;
                    var bas = TimeOnly.FromDateTime(r.Baslangic);
                    var bit = TimeOnly.FromDateTime(r.Bitis);
                    if (!await db.VeterinerHizmetleri.AnyAsync(x =>
                        x.HizmetId == r.HizmetId && x.VeterinerId == r.VeterinerId) ||
                        !await db.KlinikCalismaSaatleri.AnyAsync(x => x.Gun == gun &&
                            x.AcilisSaati <= bas && x.KapanisSaati >= bit) ||
                        !await db.Musaitlikler.AnyAsync(x => x.VeterinerId == r.VeterinerId &&
                            x.Gun == gun && x.BaslangicSaati <= bas && x.BitisSaati >= bit))
                        return RandevuSonuc.Ret("Hizmet veya çalışma saatleri değişti. Randevu artık uygun değil.");
                    if (await db.Randevular.AnyAsync(x => x.Id != id &&
                        (x.Durum == RandevuDurumu.Bekliyor || x.Durum == RandevuDurumu.Onaylandi) &&
                        (x.EvcilHayvanId == r.EvcilHayvanId || x.VeterinerId == r.VeterinerId) &&
                        x.Baslangic < r.Bitis && x.Bitis > r.Baslangic))
                        return RandevuSonuc.Ret("Başka bir randevu ile çakışıyor.");
                    r.Durum = RandevuDurumu.Onaylandi;
                }
                else r.Durum = RandevuDurumu.Reddedildi;
                break;
            case "iptal":
                if (!admin && !sahibi) return RandevuSonuc.Yok();
                if (r.Baslangic <= simdi || r.Durum is not
                    (RandevuDurumu.Bekliyor or RandevuDurumu.Onaylandi))
                    return RandevuSonuc.Ret("Yalnızca gelecekteki aktif randevu iptal edilebilir.");
                r.Durum = RandevuDurumu.IptalEdildi;
                break;
            case "sil":
                if (!admin && !sahibi) return RandevuSonuc.Yok();
                if (r.Durum is not (RandevuDurumu.Reddedildi or RandevuDurumu.IptalEdildi))
                    return RandevuSonuc.Ret("Sadece iptal edilen veya reddedilen kayıtlar silinebilir.");
                db.Randevular.Remove(r);
                break;
            case "tamamla":
            case "not":
                if (!ilgiliHekim) return RandevuSonuc.Yok();
                if (islem == "tamamla" && (r.Durum != RandevuDurumu.Onaylandi || simdi < r.Baslangic))
                    return RandevuSonuc.Ret("Onaylanmış randevu ancak başlangıç saati geldiğinde tamamlanabilir.");
                if (islem == "not" && r.Durum != RandevuDurumu.Tamamlandi)
                    return RandevuSonuc.Ret("Muayene henüz tamamlanmadı.");
                if (string.IsNullOrWhiteSpace(notMetni) || notMetni.Length > 2000)
                    return RandevuSonuc.Ret("1–2000 karakterlik bir muayene notu girin.");
                r.MuayeneNotu = notMetni.Trim();
                r.Durum = RandevuDurumu.Tamamlandi;
                break;
            default: return RandevuSonuc.Ret("Geçersiz işlem.");
        }
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return new RandevuSonuc(id, null);
    }
}
