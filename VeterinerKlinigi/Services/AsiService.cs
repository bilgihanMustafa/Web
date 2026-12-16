using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services
{
    public class AsiService
    {
        private readonly ApplicationDbContext _context;

        public AsiService(ApplicationDbContext context)
        {
            _context = context;
        }

        public IQueryable<EvcilHayvan> ErisilebilirHayvanlar(
            ClaimsPrincipal user)
        {
            var kullaniciId = user.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (user.Identity?.IsAuthenticated != true ||
                string.IsNullOrEmpty(kullaniciId))
                return _context.EvcilHayvanlar.Where(h => false);

            if (user.IsInRole("Admin"))
                return _context.EvcilHayvanlar;

            if (user.IsInRole("Veteriner"))
            {
                return _context.EvcilHayvanlar.Where(h =>
                    _context.Randevular.Any(r =>
                        r.EvcilHayvanId == h.Id &&
                        r.Veteriner!.KullaniciId == kullaniciId &&
                        (r.Durum == RandevuDurumu.Onaylandi ||
                         r.Durum == RandevuDurumu.Tamamlandi)));
            }

            if (user.IsInRole("Uye"))
            {
                return _context.EvcilHayvanlar.Where(h =>
                    h.SahipId == kullaniciId);
            }

            return _context.EvcilHayvanlar.Where(h => false);
        }

        public IQueryable<AsiKaydi> ErisilebilirKayitlar(
            ClaimsPrincipal user)
        {
            var hayvanlar = ErisilebilirHayvanlar(user);

            return _context.AsiKayitlari.Where(a =>
                hayvanlar.Any(h => h.Id == a.EvcilHayvanId));
        }

        public Task<List<AsiKaydi>> TakvimAsync(
            int hayvanId, ClaimsPrincipal user)
        {
            return ErisilebilirKayitlar(user)
                .Where(a => a.EvcilHayvanId == hayvanId)
                .OrderByDescending(a => a.UygulamaTarihi)
                .ToListAsync();
        }
    }
}