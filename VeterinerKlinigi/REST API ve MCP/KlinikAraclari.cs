using ModelContextProtocol.Server;
using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Entegrasyon;

[McpServerToolType]
public sealed class KlinikAraclari
{
    private static readonly JsonSerializerOptions JsonAyar = new(JsonSerializerDefaults.Web);
    private static string Yanit<T>(T veri) => JsonSerializer.Serialize(veri, JsonAyar);
    private static bool TarihOku(string? deger, out DateOnly gun) =>
        DateOnly.TryParseExact(deger, "yyyy-MM-dd", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out gun);

    [McpServerTool(Name = "secenekler", ReadOnly = true)]
    [Description("Üyenin kendi hayvanlarını ve klinik hizmetlerini numaralarıyla listeler. Kimlikleri tahmin etmek yerine bu aracı kullanın.")]
    public static async Task<string> Secenekler(ClaimsPrincipal user, KlinikSorgu sorgu)
    {
        var hayvanlar = await sorgu.Hayvanlar(user);
        var hizmetler = await sorgu.Hizmetler();
        return Yanit(new { hayvanlar, hizmetler });
    }

    [McpServerTool(Name = "asi_takvimi", ReadOnly = true)]
    [Description("Üyenin seçtiği hayvanın kayıtlı aşı geçmişini ve yaklaşan doz tarihlerini getirir.")]
    public static async Task<string> AsiTakvimi(ClaimsPrincipal user, KlinikSorgu sorgu,
        [Description("secenekler aracındaki hayvan numarası")] int hayvanId)
    {
        var takvim = await sorgu.Takvim(user, hayvanId);
        return takvim == null ? "Hayvan bulunamadı." : Yanit(takvim);
    }

    [McpServerTool(Name = "uygun_saatler", ReadOnly = true)]
    [Description("Hayvan ve hizmet için seçilen tarihte uygun veterinerleri, numaralarını ve Türkiye saatiyle başlangıç saatlerini getirir.")]
    public static async Task<string> UygunSaatler(ClaimsPrincipal user, RandevuService servis,
        int hayvanId, int hizmetId, [Description("yyyy-MM-dd biçiminde tarih")] string tarih)
    {
        if (!TarihOku(tarih, out var gun)) return "Tarihi yyyy-MM-dd biçiminde yazın.";
        var uygun = await servis.UygunSaatlerAsync(user, hayvanId, hizmetId, gun);
        if (uygun == null) return "Hayvan veya hizmet bulunamadı.";
        return uygun.Count == 0 ? "Seçilen gün için boş saat yok." : Yanit(uygun);
    }

    [McpServerTool(Name = "randevu_olustur", ReadOnly = false)]
    [Description("Üye hekim, hizmet ve saati açıkça onayladıktan sonra Bekliyor durumunda randevu oluşturur. Önce uygun_saatler ile seçim yapın.")]
    public static async Task<string> RandevuOlustur(ClaimsPrincipal user, RandevuService servis,
        int hayvanId, int hizmetId, int veterinerId,
        [Description("yyyy-MM-dd biçiminde tarih")] string tarih,
        [Description("HH:mm biçiminde Türkiye saati")] string saat,
        [Description("Yalnızca üye randevu talebini onayladıysa true gönderin.")] bool onay)
    {
        if (!onay) return "Kayıt yapılmadı. Randevu talebi için üye onayı gerekli.";
        if (!TarihOku(tarih, out var gun) ||
            !TimeOnly.TryParseExact(saat, "HH:mm", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var zaman))
            return "Tarih yyyy-MM-dd ve saat HH:mm biçiminde olmalıdır.";
        var sonuc = await servis.KaydetAsync(user, new RandevuFormModel
        {
            Id = 0, EvcilHayvanId = hayvanId, HizmetId = hizmetId,
            VeterinerId = veterinerId, Tarih = gun, Saat = zaman
        });
        if (sonuc.Hata != null) return Yanit(new { basarili = false, hata = sonuc.Hata });
        return Yanit(new { basarili = true, randevuId = sonuc.Id, durum = "Bekliyor", tarih, saat });
    }
}
