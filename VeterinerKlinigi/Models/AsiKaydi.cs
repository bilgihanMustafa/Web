using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models
{
    public class AsiKaydi
    {
        public int Id { get; set; }

        public int EvcilHayvanId { get; set; }

        public EvcilHayvan? EvcilHayvan { get; set; }

        [Required(ErrorMessage = "Aşı adı zorunludur.")]
        [StringLength(100)]
        public string AsiAdi { get; set; } = string.Empty;

        [DataType(DataType.Date)]
        public DateOnly UygulamaTarihi { get; set; }

        [DataType(DataType.Date)]
        public DateOnly? SonrakiDozTarihi { get; set; }
    }
}