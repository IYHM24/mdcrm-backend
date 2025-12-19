using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using Models;

namespace Backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize] // Requiere autenticación
    public class RolesController : ControllerBase
    {
        private readonly RoleManager<ApplicationRole> _roleManager;
        private readonly UserManager<ApplicationUser> _userManager;

        public RolesController(
            RoleManager<ApplicationRole> roleManager,
            UserManager<ApplicationUser> userManager)
        {
            _roleManager = roleManager;
            _userManager = userManager;
        }

        [HttpGet]
        public async Task<IActionResult> GetRoles()
        {
            var roles = _roleManager.Roles.Select(r => new
            {
                r.Id,
                r.Name,
                r.Description,
                r.CreatedAt,
                r.IsActive
            }).ToList();

            return Ok(roles);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")] // Solo administradores pueden crear roles
        public async Task<IActionResult> CreateRole([FromBody] CreateRoleModel model)
        {
            var role = new ApplicationRole
            {
                Name = model.Name,
                Description = model.Description,
                CreatedAt = DateTime.UtcNow,
                IsActive = true
            };

            var result = await _roleManager.CreateAsync(role);

            if (result.Succeeded)
            {
                return Ok(new { message = "Rol creado exitosamente" });
            }

            return BadRequest(result.Errors);
        }

        [HttpPost("{roleId}/assign-user/{userId}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> AssignUserToRole(int roleId, int userId)
        {
            var role = await _roleManager.FindByIdAsync(roleId.ToString());
            var user = await _userManager.FindByIdAsync(userId.ToString());

            if (role == null || user == null)
            {
                return NotFound(new { message = "Usuario o rol no encontrado" });
            }

            var result = await _userManager.AddToRoleAsync(user, role.Name!);

            if (result.Succeeded)
            {
                return Ok(new { message = "Rol asignado exitosamente" });
            }

            return BadRequest(result.Errors);
        }

        [HttpDelete("{roleId}/remove-user/{userId}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> RemoveUserFromRole(int roleId, int userId)
        {
            var role = await _roleManager.FindByIdAsync(roleId.ToString());
            var user = await _userManager.FindByIdAsync(userId.ToString());

            if (role == null || user == null)
            {
                return NotFound(new { message = "Usuario o rol no encontrado" });
            }

            var result = await _userManager.RemoveFromRoleAsync(user, role.Name!);

            if (result.Succeeded)
            {
                return Ok(new { message = "Rol removido exitosamente" });
            }

            return BadRequest(result.Errors);
        }
    }

    public class CreateRoleModel
    {
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
    }
}