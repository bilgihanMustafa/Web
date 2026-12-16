using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers
{
    [Authorize(Roles = "Admin")]
    public class CalismaController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CalismaController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(int? veterinerId)
        {
            var veterinerler = await _context.Veterinerler
                .OrderBy(v => v.AdSoyad)
                .ToListAsync();

            veterinerId ??= veterinerler.FirstOrDefault()?.Id;

            if (veterinerId.HasValue &&
                !veterinerler.Any(v => v.Id == veterinerId.Value))
                return NotFound();

            var model = new CalismaModel
            {
                VeterinerId = veterinerId,
                Veterinerler = veterinerler,

                Hizmetler = await _context.Hizmetler
                    .OrderBy(h => h.Ad)
                    .ToListAsync(),

                KlinikSaatleri = await _context.KlinikCalismaSaatleri
                    .OrderBy(k => k.Gun)
                    .ToListAsync(),

                SeciliHizmetler = await _context.VeterinerHizmetleri
                    .Where(v => v.VeterinerId == veterinerId)
                    .Select(v => v.HizmetId)
                    .ToListAsync(),

                Musaitlikler = await _context.Musaitlikler
                    .Where(m => m.VeterinerId == veterinerId)
                    .OrderBy(m => m.Gun)
                    .ToListAsync()
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> HizmetleriKaydet(
            int veterinerId, int[]? hizmetIds)
        {
            if (!await _context.Veterinerler
                .AnyAsync(v => v.Id == veterinerId))
                return NotFound();

            var ids = (hizmetIds ?? Array.Empty<int>())
                .Distinct().ToList();

            if (ids.Count > 0 &&
                await _context.Hizmetler.CountAsync(
                    h => ids.Contains(h.Id)) != ids.Count)
                return BadRequest();

            var mevcut = await _context.VeterinerHizmetleri
                .Where(v => v.VeterinerId == veterinerId)
                .ToListAsync();

            _context.VeterinerHizmetleri.RemoveRange(
                mevcut.Where(v => !ids.Contains(v.HizmetId)));

            foreach (int hizmetId in ids)
            {
                if (!mevcut.Any(v => v.HizmetId == hizmetId))
                {
                    _context.VeterinerHizmetleri.Add(
                        new VeterinerHizmet
                        {
                            VeterinerId = veterinerId,
                            HizmetId = hizmetId
                        });
                }
            }

            await _context.SaveChangesAsync();

            TempData["Mesaj"] = "Veteriner hizmetleri kaydedildi.";

            return RedirectToAction(nameof(Index),
                new { veterinerId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MusaitlikEkle(
            int veterinerId,
            DayOfWeek gun,
            TimeOnly? baslangic,
            TimeOnly? bitis)
        {
            if (!await _context.Veterinerler
                .AnyAsync(v => v.Id == veterinerId))
                return NotFound();

            if (!ModelState.IsValid ||
                !Enum.IsDefined(gun) ||
                !baslangic.HasValue ||
                !bitis.HasValue ||
                baslangic.Value >= bitis.Value)
            {
                TempData["Hata"] = "Geçerli saat aralığı giriniz.";

                return RedirectToAction(nameof(Index),
                    new { veterinerId });
            }

            var saatler = await _context.Musaitlikler
                .Where(m => m.VeterinerId == veterinerId &&
                            m.Gun == gun)
                .ToListAsync();

            bool cakisma = saatler.Any(m =>
                baslangic.Value < m.BitisSaati &&
                bitis.Value > m.BaslangicSaati);

            if (cakisma)
            {
                TempData["Hata"] = "Müsaitlik saatleri çakışıyor.";
            }
            else
            {
                _context.Musaitlikler.Add(new Musaitlik
                {
                    VeterinerId = veterinerId,
                    Gun = gun,
                    BaslangicSaati = baslangic.Value,
                    BitisSaati = bitis.Value
                });

                await _context.SaveChangesAsync();

                TempData["Mesaj"] = "Müsaitlik eklendi.";
            }

            return RedirectToAction(nameof(Index),
                new { veterinerId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MusaitlikSil(
            int id, int veterinerId)
        {
            var kayit = await _context.Musaitlikler
                .FirstOrDefaultAsync(m =>
                    m.Id == id && m.VeterinerId == veterinerId);

            if (kayit == null)
                return NotFound();

            _context.Musaitlikler.Remove(kayit);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index),
                new { veterinerId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> KlinikSaatEkle(
            DayOfWeek gun,
            TimeOnly? acilis,
            TimeOnly? kapanis,
            int? veterinerId)
        {
            if (!ModelState.IsValid ||
                !Enum.IsDefined(gun) ||
                !acilis.HasValue ||
                !kapanis.HasValue ||
                acilis.Value >= kapanis.Value)
            {
                TempData["Hata"] = "Geçerli çalışma saati giriniz.";

                return RedirectToAction(nameof(Index),
                    new { veterinerId });
            }

            var saatler = await _context.KlinikCalismaSaatleri
                .Where(k => k.Gun == gun)
                .ToListAsync();

            bool cakisma = saatler.Any(k =>
                acilis.Value < k.KapanisSaati &&
                kapanis.Value > k.AcilisSaati);

            if (cakisma)
            {
                TempData["Hata"] = "Klinik saatleri çakışıyor.";
            }
            else
            {
                _context.KlinikCalismaSaatleri.Add(
                    new KlinikCalismaSaati
                    {
                        Gun = gun,
                        AcilisSaati = acilis.Value,
                        KapanisSaati = kapanis.Value
                    });

                await _context.SaveChangesAsync();

                TempData["Mesaj"] = "Klinik çalışma saati eklendi.";
            }

            return RedirectToAction(nameof(Index),
                new { veterinerId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> KlinikSaatSil(
            int id, int? veterinerId)
        {
            var kayit = await _context.KlinikCalismaSaatleri
                .FindAsync(id);

            if (kayit == null)
                return NotFound();

            _context.KlinikCalismaSaatleri.Remove(kayit);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index),
                new { veterinerId });
        }
    }
}