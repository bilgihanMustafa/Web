using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers
{
    [Authorize(Roles = "Admin")]
    public class HizmetController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HizmetController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var hizmetler = await _context.Hizmetler
                .OrderBy(h => h.Ad)
                .ToListAsync();

            return View(hizmetler);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View("Form", new Hizmet());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("Ad,Aciklama,SureDakika,Ucret")] Hizmet hizmet)
        {
            if (!ModelState.IsValid)
                return View("Form", hizmet);

            _context.Hizmetler.Add(hizmet);
            await _context.SaveChangesAsync();

            TempData["Mesaj"] = "Hizmet başarıyla eklendi.";

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var hizmet = await _context.Hizmetler.FindAsync(id);

            if (hizmet == null)
                return NotFound();

            return View("Form", hizmet);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("Ad,Aciklama,SureDakika,Ucret")] Hizmet hizmet)
        {
            var mevcutHizmet = await _context.Hizmetler.FindAsync(id);

            if (mevcutHizmet == null)
                return NotFound();

            hizmet.Id = id;

            if (!ModelState.IsValid)
                return View("Form", hizmet);

            mevcutHizmet.Ad = hizmet.Ad;
            mevcutHizmet.Aciklama = hizmet.Aciklama;
            mevcutHizmet.SureDakika = hizmet.SureDakika;
            mevcutHizmet.Ucret = hizmet.Ucret;

            await _context.SaveChangesAsync();

            TempData["Mesaj"] = "Hizmet başarıyla güncellendi.";

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var hizmet = await _context.Hizmetler.FindAsync(id);

            if (hizmet == null)
                return NotFound();

            bool randevusuVar = await _context.Randevular
                .AnyAsync(r => r.HizmetId == id);

            bool veterinereAtanmis = await _context.VeterinerHizmetleri
                .AnyAsync(v => v.HizmetId == id);

            if (randevusuVar || veterinereAtanmis)
            {
                TempData["Hata"] =
                    "İlişkili kaydı bulunan hizmet silinemez.";

                return RedirectToAction(nameof(Index));
            }

            _context.Hizmetler.Remove(hizmet);

            try
            {
                await _context.SaveChangesAsync();
                TempData["Mesaj"] = "Hizmet başarıyla silindi.";
            }
            catch (DbUpdateException)
            {
                TempData["Hata"] = "Hizmet silinemedi.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}