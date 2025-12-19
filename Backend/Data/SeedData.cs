using Microsoft.AspNetCore.Identity;
using Models;

namespace Backend.Data
{
    public static class SeedData
    {
        public static async Task InitializeAsync(
            RoleManager<ApplicationRole> roleManager,
            UserManager<ApplicationUser> userManager)
        {
            // Crear roles iniciales
            string[] roles = { "Admin", "Supervisor", "Analista", "Usuario" };

            foreach (string roleName in roles)
            {
                if (!await roleManager.RoleExistsAsync(roleName))
                {
                    var role = new ApplicationRole
                    {
                        Name = roleName,
                        Description = GetRoleDescription(roleName),
                        CreatedAt = DateTime.UtcNow,
                        IsActive = true
                    };
                    await roleManager.CreateAsync(role);
                }
            }

            // Crear usuario administrador por defecto
            var adminEmail = "admin@mdcrm.com";
            var adminUser = await userManager.FindByEmailAsync(adminEmail);
            
            if (adminUser == null)
            {
                adminUser = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    FirstName = "Administrador",
                    LastName = "Sistema",
                    DocumentNumber = "12345678",
                    CreatedAt = DateTime.UtcNow,
                    EmailConfirmed = true,
                    IsActive = true
                };

                var result = await userManager.CreateAsync(adminUser, "Admin123!");
                
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(adminUser, "Admin");
                }
            }
        }

        private static string GetRoleDescription(string roleName)
        {
            return roleName switch
            {
                "Admin" => "Administrador del sistema con acceso completo",
                "Supervisor" => "Supervisor con permisos de gestión",
                "Analista" => "Analista con permisos de creación y edición",
                "Usuario" => "Usuario básico con permisos de lectura",
                _ => "Rol personalizado"
            };
        }
    }
}