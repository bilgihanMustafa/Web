namespace VeterinerKlinigi.Models
{
    public class CalismaModel
    {
        public int? VeterinerId { get; set; }

        public List<Veteriner> Veterinerler { get; set; } = new();

        public List<Hizmet> Hizmetler { get; set; } = new();

        public List<int> SeciliHizmetler { get; set; } = new();

        public List<Musaitlik> Musaitlikler { get; set; } = new();

        public List<KlinikCalismaSaati> KlinikSaatleri { get; set; }
            = new();
    }
}