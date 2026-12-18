using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using ModelContextProtocol.AspNetCore;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;

namespace VeterinerKlinigi.Entegrasyon;

public static class KlinikEntegrasyon
{
    public const string Sema = "KlinikMcp";
    public static void Ekle(IServiceCollection services)
    {
        services.AddMemoryCache();
        services.AddSingleton<KlinikAnahtarlari>();
        services.AddScoped<KlinikSorgu>();
        // Identity'nin MVC için kullandığı varsayılan çerez şemasını koru.
        services.AddAuthentication()
            .AddScheme<AuthenticationSchemeOptions, KlinikMcpKimlik>(Sema, _ => { });
        services.AddAuthorization();
        services.AddMcpServer()
            .WithHttpTransport(o => o.SessionMode = HttpServerSessionMode.Stateless)
            .WithTools<KlinikAraclari>();
    }

    public static void Bagla(WebApplication app)
    {
        // REST denetleyicilerini mevcut MapControllerRoute eşler.
        // MCP yalnızca bu özel şema ile doğrulanan üyeleri kabul eder.
        var kural = new AuthorizationPolicyBuilder(Sema)
            .RequireAuthenticatedUser().RequireRole("Uye").Build();
        app.MapMcp("/mcp").RequireAuthorization(kural);
    }
}

// Tek sunuculu yerel ödev için. Uygulama kapanınca tüm anahtarlar geçersizleşir.
public sealed class KlinikAnahtarlari(IMemoryCache cache)
{
    public sealed record Kayit(string UyeId, string? Damga);
    private static string Ozet(string anahtar) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(anahtar)));

    public string Uret(IdentityUser uye)
    {
        var anahtar = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var ozet = Ozet(anahtar);
        var sure = TimeSpan.FromMinutes(15);
        cache.Set("klinik:mcp:uye:" + uye.Id, ozet, sure);
        cache.Set("klinik:mcp:anahtar:" + ozet, new Kayit(uye.Id, uye.SecurityStamp), sure);
        return anahtar;
    }

    public void Iptal(string uyeId) => cache.Remove("klinik:mcp:uye:" + uyeId);

    public Kayit? Bul(string anahtar)
    {
        if (anahtar.Length != 64) return null;
        var ozet = Ozet(anahtar);
        var kayit = cache.Get<Kayit>("klinik:mcp:anahtar:" + ozet);
        return kayit != null && cache.Get<string>("klinik:mcp:uye:" + kayit.UyeId) == ozet
            ? kayit : null;
    }
}

public sealed class KlinikMcpKimlik(IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger, UrlEncoder encoder, KlinikAnahtarlari anahtarlar,
    UserManager<IdentityUser> uyeler)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.IsHttps) return AuthenticateResult.Fail("HTTPS gerekli.");
        var baslik = Request.Headers["Authorization"].ToString();
        if (!baslik.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return AuthenticateResult.NoResult();
        var kayit = anahtarlar.Bul(baslik[7..].Trim());
        if (kayit == null) return AuthenticateResult.Fail("Anahtar geçersiz veya süresi dolmuş.");
        var uye = await uyeler.FindByIdAsync(kayit.UyeId);
        if (uye == null || uye.SecurityStamp != kayit.Damga ||
            await uyeler.IsLockedOutAsync(uye) || !await uyeler.IsInRoleAsync(uye, "Uye"))
            return AuthenticateResult.Fail("Üye erişimi yok.");
        var kimlik = new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, uye.Id),
            new Claim(ClaimTypes.Role, "Uye")
        }, Scheme.Name);
        return AuthenticateResult.Success(new AuthenticationTicket(
            new ClaimsPrincipal(kimlik), Scheme.Name));
    }
}
