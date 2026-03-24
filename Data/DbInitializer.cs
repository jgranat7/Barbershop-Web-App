using Microsoft.AspNetCore.Identity;

namespace BarbershopWebApp.Data
{
    public static class DbInitializer
    {
        public static async Task SeedRolesAndUsersAsync(IServiceProvider services)
        {
            using var scope = services.CreateScope();

            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();

            string[] roles = { "Barber", "Client" };

            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }

            var barberEmail = "barber@local.test";
            var barberPassword = "Passw0rd!";

            var barberUser = await userManager.FindByEmailAsync(barberEmail);
            if (barberUser == null)
            {
                barberUser = new IdentityUser
                {
                    UserName = barberEmail,
                    Email = barberEmail,
                    EmailConfirmed = true
                };

                var result = await userManager.CreateAsync(barberUser, barberPassword);
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(barberUser, "Barber");
                }
            }
        }
    }
}