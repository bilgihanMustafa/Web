using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models
{
    public class HayvanFormModel
    {
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string Ad { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string Tur { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        public string Irk { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Date)]
        public DateOnly? DogumTarihi { get; set; }

        [Range(0.01, 1000)]
        public double Kilo { get; set; }
    }

    public class AsiFormModel
    {
        public int Id { get; set; }

        public int EvcilHayvanId { get; set; }

        [Required]
        [StringLength(100)]
        public string AsiAdi { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Date)]
        public DateOnly? UygulamaTarihi { get; set; }

        [DataType(DataType.Date)]
        public DateOnly? SonrakiDozTarihi { get; set; }
    }

    public class AsiIndexModel
    {
        public int? HayvanId { get; set; }

        public List<EvcilHayvan> Hayvanlar { get; set; } = new();

        public List<AsiKaydi> Asilar { get; set; } = new();
    }
}