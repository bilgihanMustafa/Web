using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers;

[Authorize(Roles = "Uye,Admin,Veteriner")]
public class RandevuController(RandevuService servis) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var liste = await servis.Gorunenler(User).AsNoTracking()
            .Include(x => x.EvcilHayvan).Include(x => x.Veteriner).Include(x => x.Hizmet)
            .OrderByDescending(x => x.Baslangic).ToListAsync();
        return View(liste);
    }

    [HttpGet, Authorize(Roles = "Uye")]
    public async Task<IActionResult> Form(int id = 0)
    {
        var f = new RandevuFormModel { Id = id, Tarih = DateOnly.FromDateTime(RandevuService.Simdi) };
        if (id < 0 || !await servis.FormuDoldur(User, f, true)) return NotFound();
        return View(f);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Uye")]
    public async Task<IActionResult> Form(RandevuFormModel model)
    {
        if (ModelState.IsValid)
        {
            var sonuc = await servis.KaydetAsync(User, model);
            if (sonuc.Bulunamadi) return NotFound();
            if (sonuc.Hata == null)
            {
                TempData["RandevuMesaj"] = "Randevu kaydedildi. Onay bekliyor.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.AddModelError("", sonuc.Hata);
        }
        if (model.Id < 0 || !await servis.FormuDoldur(User, model, false)) return NotFound();
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Islem(int id, string islem, string? notMetni)
    {
        if (!ModelState.IsValid) return BadRequest();
        var sonuc = await servis.IslemAsync(User, id, islem, notMetni);
        if (sonuc.Bulunamadi) return NotFound();
        if (sonuc.Hata != null) TempData["RandevuHata"] = sonuc.Hata;
        else TempData["RandevuMesaj"] = "İşlem kaydedildi.";
        return RedirectToAction(nameof(Index));
    }
}

[ApiController, Route("api/randevu"), Authorize(Roles = "Uye")]
public class RandevuSaatApiController(RandevuService servis) : ControllerBase
{
    [HttpGet("saatler")]
    public async Task<ActionResult<List<HekimSaatDto>>> Saatler(
        int hayvanId, int hizmetId, DateOnly tarih, int haricId = 0)
    {
        if (hayvanId < 1 || hizmetId < 1 || tarih == default || haricId < 0)
            return BadRequest("Geçerli hayvan, hizmet ve tarih seçin.");
        var sonuc = await servis.UygunSaatlerAsync(User, hayvanId, hizmetId, tarih, haricId);
        if (sonuc == null) return NotFound();
        return Ok(sonuc);
    }
}
