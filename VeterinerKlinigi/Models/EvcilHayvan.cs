using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinigi.Models
{
    public class EvcilHayvan
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Hayvan adı zorunludur.")]
        [StringLength(50)]
        public string Ad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Hayvan türü zorunludur.")]
        [StringLength(50)]
        public string Tur { get; set; } = string.Empty;

        [Required(ErrorMessage = "Irk bilgisi zorunludur.")]
        [StringLength(100)]
        public string Irk { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Date)]
        public DateOnly DogumTarihi { get; set; }

        [Range(0.01, 1000, ErrorMessage = "Geçerli bir kilo giriniz.")]
        public double Kilo { get; set; }

        [Required]
        public string SahipId { get; set; } = string.Empty;

        public IdentityUser? Sahip { get; set; }
    }
}