using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace VeterinerKlinigi.Entegrasyon;

[Authorize(Roles = "Uye"), RequireHttps, Route("McpBaglanti")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class McpBaglantiController(UserManager<IdentityUser> uyeler,
    KlinikAnahtarlari anahtarlar) : Controller
{
    private const string Sayfa = "~/REST API ve MCP/Baglanti.cshtml";

    [HttpGet]
    public IActionResult Index() => View(Sayfa);

    [HttpPost("Olustur"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Olustur()
    {
        var uye = await uyeler.GetUserAsync(User);
        if (uye == null || await uyeler.IsLockedOutAsync(uye) ||
            !await uyeler.IsInRoleAsync(uye, "Uye")) return Forbid();
        ViewData["Anahtar"] = anahtarlar.Uret(uye);
        return View(Sayfa);
    }

    [HttpPost("Iptal"), ValidateAntiForgeryToken]
    public IActionResult Iptal()
    {
        var id = uyeler.GetUserId(User);
        if (id == null) return Forbid();
        anahtarlar.Iptal(id);
        ViewData["Iptal"] = true;
        return View(Sayfa);
    }
}
