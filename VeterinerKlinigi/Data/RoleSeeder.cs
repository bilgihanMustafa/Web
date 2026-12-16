using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinigi.Data
{
    public static class RoleSeeder
    {
        public static async Task InitializeAsync(WebApplication app)
        {
            using var scope = app.Services.CreateScope();

            var roleManager = scope.ServiceProvider
                .GetRequiredService<RoleManager<IdentityRole>>();

            var userManager = scope.ServiceProvider
                .GetRequiredService<UserManager<IdentityUser>>();

            string[] roller = { "Admin", "Veteriner", "Uye" };

            foreach (var rol in roller)
            {
                if (!await roleManager.RoleExistsAsync(rol))
                {
                    KontrolEt(await roleManager.CreateAsync(
                        new IdentityRole(rol)));
                }
            }

            // Ödeve özel yönetici hesabı sadece
            // yerel geliştirme ortamında oluşturulur.
            if (!app.Environment.IsDevelopment())
                return;

            var email = app.Configuration["Admin:Email"];
            var sifre = app.Configuration["Admin:Password"];

            if (string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(sifre))
                return;

            var admin = await userManager.FindByEmailAsync(email);

            if (admin == null)
            {
                admin = new IdentityUser
                {
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true
                };

                admin.PasswordHash = userManager.PasswordHasher
                    .HashPassword(admin, sifre);

                KontrolEt(await userManager.CreateAsync(admin));

                KontrolEt(await userManager.AddToRoleAsync(
                    admin, "Admin"));
            }
            else if (!await userManager.IsInRoleAsync(admin, "Admin"))
            {
                throw new InvalidOperationException(
                    "Yönetici e-postası başka bir kullanıcıya ait.");
            }
        }

        private static void KontrolEt(IdentityResult sonuc)
        {
            if (!sonuc.Succeeded)
            {
                throw new InvalidOperationException(
                    string.Join(", ",
                        sonuc.Errors.Select(e => e.Description)));
            }
        }
    }
}