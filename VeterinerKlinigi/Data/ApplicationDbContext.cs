using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Data
{
    public class ApplicationDbContext : IdentityDbContext
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Hizmet> Hizmetler { get; set; } = default!;

        public DbSet<Veteriner> Veterinerler { get; set; } = default!;

        public DbSet<EvcilHayvan> EvcilHayvanlar { get; set; } = default!;

        public DbSet<AsiKaydi> AsiKayitlari { get; set; } = default!;

        public DbSet<Musaitlik> Musaitlikler { get; set; } = default!;

        public DbSet<VeterinerHizmet> VeterinerHizmetleri { get; set; } = default!;

        public DbSet<KlinikCalismaSaati> KlinikCalismaSaatleri { get; set; } = default!;

        public DbSet<Randevu> Randevular { get; set; } = default!;

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<Randevu>()
                .HasOne(r => r.EvcilHayvan)
                .WithMany()
                .HasForeignKey(r => r.EvcilHayvanId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Randevu>()
                .HasOne(r => r.Veteriner)
                .WithMany()
                .HasForeignKey(r => r.VeterinerId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Randevu>()
                .HasOne(r => r.Hizmet)
                .WithMany()
                .HasForeignKey(r => r.HizmetId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}