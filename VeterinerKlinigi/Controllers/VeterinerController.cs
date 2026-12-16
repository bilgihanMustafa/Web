using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers
{
    [Authorize(Roles = "Admin")]
    public class VeterinerController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public VeterinerController(
            ApplicationDbContext context,
            UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var veterinerler = await _context.Veterinerler
                .Include(v => v.Kullanici)
                .OrderBy(v => v.AdSoyad)
                .ToListAsync();

            return View(veterinerler);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View("Form", new VeterinerFormModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            VeterinerFormModel model)
        {
            model.Id = 0;

            if (string.IsNullOrWhiteSpace(model.Email))
                ModelState.AddModelError("Email",
                    "E-posta zorunludur.");

            if (string.IsNullOrWhiteSpace(model.Sifre))
                ModelState.AddModelError("Sifre",
                    "Şifre zorunludur.");

            if (!ModelState.IsValid)
                return View("Form", model);

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            var kullanici = new IdentityUser
            {
                UserName = model.Email,
                Email = model.Email,
                EmailConfirmed = true
            };

            var sonuc = await _userManager.CreateAsync(
                kullanici, model.Sifre!);

            if (!sonuc.Succeeded)
            {
                foreach (var hata in sonuc.Errors)
                    ModelState.AddModelError("", hata.Description);

                return View("Form", model);
            }

            var rolSonucu = await _userManager.AddToRoleAsync(
                kullanici, "Veteriner");

            if (!rolSonucu.Succeeded)
            {
                ModelState.AddModelError("",
                    "Veteriner rolü atanamadı.");

                return View("Form", model);
            }

            var veteriner = new Veteriner
            {
                AdSoyad = model.AdSoyad,
                Uzmanlik = model.Uzmanlik,
                Aciklama = model.Aciklama,
                KullaniciId = kullanici.Id
            };

            _context.Veterinerler.Add(veteriner);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            TempData["Mesaj"] =
                "Veteriner ve kullanıcı hesabı oluşturuldu.";

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var veteriner = await _context.Veterinerler
                .Include(v => v.Kullanici)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (veteriner == null)
                return NotFound();

            var model = new VeterinerFormModel
            {
                Id = veteriner.Id,
                AdSoyad = veteriner.AdSoyad,
                Uzmanlik = veteriner.Uzmanlik,
                Aciklama = veteriner.Aciklama,
                Email = veteriner.Kullanici?.Email
            };

            return View("Form", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id, VeterinerFormModel model)
        {
            var veteriner = await _context.Veterinerler
                .Include(v => v.Kullanici)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (veteriner == null)
                return NotFound();

            model.Id = id;
            model.Email = veteriner.Kullanici?.Email;

            ModelState.Remove("Email");
            ModelState.Remove("Sifre");

            if (!ModelState.IsValid)
                return View("Form", model);

            veteriner.AdSoyad = model.AdSoyad;
            veteriner.Uzmanlik = model.Uzmanlik;
            veteriner.Aciklama = model.Aciklama;

            await _context.SaveChangesAsync();

            TempData["Mesaj"] = "Veteriner güncellendi.";

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var veteriner = await _context.Veterinerler
                .Include(v => v.Kullanici)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (veteriner == null)
                return NotFound();

            bool randevusuVar = await _context.Randevular
                .AnyAsync(r => r.VeterinerId == id);

            if (randevusuVar)
            {
                TempData["Hata"] =
                    "Randevu kaydı bulunan veteriner silinemez.";

                return RedirectToAction(nameof(Index));
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            if (veteriner.Kullanici != null)
            {
                var sonuc = await _userManager.RemoveFromRoleAsync(
                    veteriner.Kullanici, "Veteriner");

                if (!sonuc.Succeeded)
                {
                    TempData["Hata"] = "Veteriner rolü kaldırılamadı.";

                    return RedirectToAction(nameof(Index));
                }

                var stampSonucu =
                    await _userManager.UpdateSecurityStampAsync(
                        veteriner.Kullanici);

                if (!stampSonucu.Succeeded)
                {
                    TempData["Hata"] = "Hesap güncellenemedi.";

                    return RedirectToAction(nameof(Index));
                }
            }

            _context.Veterinerler.Remove(veteriner);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            TempData["Mesaj"] = "Veteriner silindi.";

            return RedirectToAction(nameof(Index));
        }
    }
}