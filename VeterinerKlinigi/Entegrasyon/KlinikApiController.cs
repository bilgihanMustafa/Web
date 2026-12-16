using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace VeterinerKlinigi.Entegrasyon;

[ApiController, Route("api"), Authorize(Roles = "Admin,Uye,Veteriner")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class KlinikApiController(KlinikSorgu sorgu) : ControllerBase
{
    [HttpGet("hizmetler")]
    public async Task<IActionResult> Hizmetler() => Ok(await sorgu.Hizmetler());

    [HttpGet("veterinerler")]
    public async Task<IActionResult> Veterinerler([FromQuery] int? hizmetId = null)
    {
        if (hizmetId is <= 0) return BadRequest("Hizmet numarası pozitif olmalıdır.");
        return Ok(await sorgu.Veterinerler(hizmetId));
    }

    [HttpGet("hayvanlar")]
    public async Task<IActionResult> Hayvanlar() => Ok(await sorgu.Hayvanlar(User));

    [HttpGet("asilar/{hayvanId:int}")]
    public async Task<IActionResult> Asilar(int hayvanId)
    {
        if (hayvanId < 1) return BadRequest("Hayvan numarası pozitif olmalıdır.");
        var takvim = await sorgu.Takvim(User, hayvanId);
        if (takvim == null) return NotFound();
        return Ok(takvim);
    }

    [Authorize(Roles = "Admin"), HttpGet("raporlar")]
    public async Task<IActionResult> Raporlar(DateOnly? baslangic, DateOnly? bitis)
    {
        if (baslangic > bitis) return BadRequest("Tarih aralığı geçersiz.");
        return Ok(await sorgu.Rapor(User, baslangic, bitis));
    }
}
