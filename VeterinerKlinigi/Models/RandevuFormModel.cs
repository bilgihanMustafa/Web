using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models;

public sealed class RandevuFormModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hayvan seçin."), Range(1, int.MaxValue)]
    public int? EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "Hizmet seçin."), Range(1, int.MaxValue)]
    public int? HizmetId { get; set; }

    [Required(ErrorMessage = "Veteriner seçin."), Range(1, int.MaxValue)]
    public int? VeterinerId { get; set; }

    [Required(ErrorMessage = "Tarih seçin."), DataType(DataType.Date)]
    public DateOnly? Tarih { get; set; }

    [Required(ErrorMessage = "Uygun bir saat seçin.")]
    public TimeOnly? Saat { get; set; }

    // Seçenekleri yalnızca sunucu doldurur.
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever]
    public List<HayvanSecenek> Hayvanlar { get; set; } = new();
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever]
    public List<HizmetSecenek> Hizmetler { get; set; } = new();
}

public sealed record HayvanSecenek(int Id, string Ad, string Tur);
public sealed record HizmetSecenek(int Id, string Ad, int SureDakika, decimal Ucret);
public sealed record HekimSaatDto(int VeterinerId, string AdSoyad, List<string> Saatler);
public sealed record RandevuSonuc(int? Id, string? Hata, bool Bulunamadi = false)
{
    public static RandevuSonuc Yok() => new(null, "Kayıt bulunamadı.", true);
    public static RandevuSonuc Ret(string hata) => new(null, hata);
}
