using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models
{
    public class Hizmet
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Hizmet adı zorunludur.")]
        [StringLength(100)]
        public string Ad { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Aciklama { get; set; }

        [Required]
        [Range(1, 1440, ErrorMessage = "Geçerli bir süre giriniz.")]
        public int SureDakika { get; set; }

        [Required]
        [Range(0, 1000000, ErrorMessage = "Geçerli bir ücret giriniz.")]
        public decimal Ucret { get; set; }
    }
}