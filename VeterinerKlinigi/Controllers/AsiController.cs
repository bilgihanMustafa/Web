using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers
{
    [Authorize(Roles = "Admin,Veteriner,Uye")]
    public class AsiController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly AsiService _asiService;

        public AsiController(
            ApplicationDbContext context,
            AsiService asiService)
        {
            _context = context;
            _asiService = asiService;
        }

        public async Task<IActionResult> Index(int? hayvanId)
        {
            var hayvanlar = await _asiService
                .ErisilebilirHayvanlar(User)
                .ToListAsync();

            hayvanId ??= hayvanlar.FirstOrDefault()?.Id;

            if (hayvanId.HasValue &&
                !hayvanlar.Any(h => h.Id == hayvanId.Value))
                return NotFound();

            var model = new AsiIndexModel
            {
                HayvanId = hayvanId,
                Hayvanlar = hayvanlar,
                Asilar = hayvanId.HasValue
                    ? await _asiService.TakvimAsync(hayvanId.Value, User)
                    : new List<AsiKaydi>()
            };

            return View(model);
        }

        [Authorize(Roles = "Admin,Veteriner")]
        [HttpGet]
        public async Task<IActionResult> Create(int hayvanId)
        {
            if (!await _asiService.ErisilebilirHayvanlar(User)
                .AnyAsync(h => h.Id == hayvanId))
                return NotFound();

            return View("Form", new AsiFormModel
            {
                EvcilHayvanId = hayvanId,
                UygulamaTarihi = DateOnly.FromDateTime(DateTime.Today)
            });
        }

        [Authorize(Roles = "Admin,Veteriner")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AsiFormModel model)
        {
            if (!await _asiService.ErisilebilirHayvanlar(User)
                .AnyAsync(h => h.Id == model.EvcilHayvanId))
                return NotFound();

            model.Id = 0;
            TarihKontrolu(model);

            if (!ModelState.IsValid)
                return View("Form", model);

            _context.AsiKayitlari.Add(new AsiKaydi
            {
                EvcilHayvanId = model.EvcilHayvanId,
                AsiAdi = model.AsiAdi,
                UygulamaTarihi = model.UygulamaTarihi!.Value,
                SonrakiDozTarihi = model.SonrakiDozTarihi
            });

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index),
                new { hayvanId = model.EvcilHayvanId });
        }

        [Authorize(Roles = "Admin,Veteriner")]
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var asi = await _asiService.ErisilebilirKayitlar(User)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (asi == null)
                return NotFound();

            return View("Form", new AsiFormModel
            {
                Id = asi.Id,
                EvcilHayvanId = asi.EvcilHayvanId,
                AsiAdi = asi.AsiAdi,
                UygulamaTarihi = asi.UygulamaTarihi,
                SonrakiDozTarihi = asi.SonrakiDozTarihi
            });
        }

        [Authorize(Roles = "Admin,Veteriner")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id, AsiFormModel model)
        {
            var asi = await _asiService.ErisilebilirKayitlar(User)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (asi == null)
                return NotFound();

            model.Id = id;
            model.EvcilHayvanId = asi.EvcilHayvanId;

            ModelState.Remove("EvcilHayvanId");

            TarihKontrolu(model);

            if (!ModelState.IsValid)
                return View("Form", model);

            asi.AsiAdi = model.AsiAdi;
            asi.UygulamaTarihi = model.UygulamaTarihi!.Value;
            asi.SonrakiDozTarihi = model.SonrakiDozTarihi;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index),
                new { hayvanId = asi.EvcilHayvanId });
        }

        [Authorize(Roles = "Admin,Veteriner")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var asi = await _asiService.ErisilebilirKayitlar(User)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (asi == null)
                return NotFound();

            int hayvanId = asi.EvcilHayvanId;

            _context.AsiKayitlari.Remove(asi);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index), new { hayvanId });
        }

        private void TarihKontrolu(AsiFormModel model)
        {
            if (model.UygulamaTarihi.HasValue &&
                model.UygulamaTarihi.Value >
                DateOnly.FromDateTime(DateTime.Today))
            {
                ModelState.AddModelError("UygulamaTarihi",
                    "Uygulama tarihi ileri bir tarih olamaz.");
            }

            if (model.SonrakiDozTarihi.HasValue &&
                model.UygulamaTarihi.HasValue &&
                model.SonrakiDozTarihi.Value <=
                model.UygulamaTarihi.Value)
            {
                ModelState.AddModelError("SonrakiDozTarihi",
                    "Sonraki doz tarihi uygulama tarihinden sonra olmalıdır.");
            }
        }
    }
}