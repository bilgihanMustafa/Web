using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers
{
    [Authorize(Roles = "Admin,Uye")]
    public class HayvanController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly AsiService _asiService;

        public HayvanController(
            ApplicationDbContext context,
            AsiService asiService)
        {
            _context = context;
            _asiService = asiService;
        }

        public async Task<IActionResult> Index()
        {
            var hayvanlar = await _asiService
                .ErisilebilirHayvanlar(User)
                .Include(h => h.Sahip)
                .ToListAsync();

            return View(hayvanlar);
        }

        [Authorize(Roles = "Uye")]
        [HttpGet]
        public IActionResult Create()
        {
            return View("Form", new HayvanFormModel());
        }

        [Authorize(Roles = "Uye")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(HayvanFormModel model)
        {
            model.Id = 0;

            if (model.DogumTarihi.HasValue &&
                model.DogumTarihi.Value >
                DateOnly.FromDateTime(DateTime.Today))
            {
                ModelState.AddModelError("DogumTarihi",
                    "Doğum tarihi ileri bir tarih olamaz.");
            }

            if (!ModelState.IsValid)
                return View("Form", model);

            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var hayvan = new EvcilHayvan
            {
                Ad = model.Ad,
                Tur = model.Tur,
                Irk = model.Irk,
                DogumTarihi = model.DogumTarihi!.Value,
                Kilo = model.Kilo,
                SahipId = userId
            };

            _context.EvcilHayvanlar.Add(hayvan);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var hayvan = await _asiService
                .ErisilebilirHayvanlar(User)
                .FirstOrDefaultAsync(h => h.Id == id);

            if (hayvan == null)
                return NotFound();

            return View("Form", new HayvanFormModel
            {
                Id = hayvan.Id,
                Ad = hayvan.Ad,
                Tur = hayvan.Tur,
                Irk = hayvan.Irk,
                DogumTarihi = hayvan.DogumTarihi,
                Kilo = hayvan.Kilo
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id, HayvanFormModel model)
        {
            var hayvan = await _asiService
                .ErisilebilirHayvanlar(User)
                .FirstOrDefaultAsync(h => h.Id == id);

            if (hayvan == null)
                return NotFound();

            model.Id = id;

            if (model.DogumTarihi.HasValue &&
                model.DogumTarihi.Value >
                DateOnly.FromDateTime(DateTime.Today))
            {
                ModelState.AddModelError("DogumTarihi",
                    "Doğum tarihi ileri bir tarih olamaz.");
            }

            if (!ModelState.IsValid)
                return View("Form", model);

            hayvan.Ad = model.Ad;
            hayvan.Tur = model.Tur;
            hayvan.Irk = model.Irk;
            hayvan.DogumTarihi = model.DogumTarihi!.Value;
            hayvan.Kilo = model.Kilo;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            var hayvan = await _asiService
                .ErisilebilirHayvanlar(User)
                .FirstOrDefaultAsync(h => h.Id == id);

            if (hayvan == null)
                return NotFound();

            if (await _context.Randevular.AnyAsync(
                    r => r.EvcilHayvanId == id) ||
                await _context.AsiKayitlari.AnyAsync(
                    a => a.EvcilHayvanId == id))
            {
                TempData["Hata"] =
                    "Sağlık geçmişi bulunan hayvan silinemez.";

                return RedirectToAction(nameof(Index));
            }

            _context.EvcilHayvanlar.Remove(hayvan);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}