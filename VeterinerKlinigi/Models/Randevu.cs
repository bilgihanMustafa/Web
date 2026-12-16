using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace VeterinerKlinigi.Models
{
    public enum RandevuDurumu
    {
        Bekliyor = 0,
        Onaylandi = 1,
        Reddedildi = 2,
        Tamamlandi = 3,
        IptalEdildi = 4
    }

    [Index(nameof(VeterinerId), nameof(Baslangic), nameof(Bitis))]
    public class Randevu
    {
        public int Id { get; set; }

        public int EvcilHayvanId { get; set; }

        public EvcilHayvan? EvcilHayvan { get; set; }

        public int VeterinerId { get; set; }

        public Veteriner? Veteriner { get; set; }

        public int HizmetId { get; set; }

        public Hizmet? Hizmet { get; set; }

        [Required]
        public DateTime Baslangic { get; set; }

        [Required]
        public DateTime Bitis { get; set; }

        [Range(1, 1440)]
        public int SureDakika { get; set; }

        [Range(0, 1000000)]
        public decimal Ucret { get; set; }

        public RandevuDurumu Durum { get; set; }
            = RandevuDurumu.Bekliyor;

        [StringLength(2000)]
        public string? MuayeneNotu { get; set; }

        public DateTime OlusturmaTarihiUtc { get; set; }
            = DateTime.UtcNow;
    }
}