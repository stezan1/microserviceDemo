using IdentityService.Models;
using Microsoft.AspNetCore.Identity;

namespace IdentityService.Data
{
    public static class RoleSeeder
    {
        public static async Task SeedRolesAsync(IServiceProvider serviceProvider)
        {
            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();

            string[] roles =
            {
                "Admin",
                "Customer"
            };
            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new
                        IdentityRole(role)
                    );
                }
            }
            var adminEmail = "admin@test.com";
            var customerEmail = "customer@test.com";

            var admin = await userManager.FindByEmailAsync(adminEmail);
            var customer = await userManager.FindByEmailAsync(customerEmail);


            if (admin == null)
            {
                admin = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail
                };


                await userManager.CreateAsync(admin, "Admin@123");


                await userManager.AddToRoleAsync(admin, "Admin");
            }

            if (customer == null)
            {
                customer = new ApplicationUser
                {
                    UserName = customerEmail,
                    Email = customerEmail
                };


                await userManager.CreateAsync(customer, "Customer@123");


                await userManager.AddToRoleAsync(customer, "Customer");
            }
        }
    }
}
