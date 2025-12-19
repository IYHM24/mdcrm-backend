using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using Backend.DTOs;

namespace Backend.Controllers
{
    /// <summary>
    /// ?? Controlador de ejemplos para demostrar diferentes tipos de autorización
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class ExampleController : ControllerBase
    {
        private readonly ILogger<ExampleController> _logger;

        public ExampleController(ILogger<ExampleController> logger)
        {
            _logger = logger;
        }

        /// <summary>
        /// ?? Endpoint público - no requiere autenticación
        /// </summary>
        /// <remarks>
        /// Este endpoint está disponible para todos los usuarios, incluso sin autenticación.
        /// Es útil para verificar que la API está funcionando.
        /// </remarks>
        /// <returns>Mensaje público con timestamp</returns>
        /// <response code="200">Respuesta exitosa con datos públicos</response>
        [HttpGet("public")]
        [ProducesResponseType(typeof(object), 200)]
        public IActionResult GetPublicData()
        {
            return Ok(new { 
                message = "Este es un endpoint público, no requiere autenticación",
                timestamp = DateTime.UtcNow,
                version = "1.0.0",
                status = "healthy"
            });
        }

        /// <summary>
        /// ?? Endpoint protegido - requiere autenticación
        /// </summary>
        /// <remarks>
        /// Este endpoint requiere que el usuario esté autenticado con un token JWT válido.
        /// Retorna información del usuario actual basada en los claims del token.
        /// </remarks>
        /// <returns>Información del usuario autenticado</returns>
        /// <response code="200">Usuario autenticado correctamente</response>
        /// <response code="401">Token no válido o expirado</response>
        [HttpGet("protected")]
        [Authorize]
        [ProducesResponseType(200)]
        [ProducesResponseType(401)]
        public IActionResult GetProtectedData()
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var email = User.FindFirst(ClaimTypes.Email)?.Value;
            var roles = User.FindAll(ClaimTypes.Role).Select(x => x.Value).ToArray();

            return Ok(new { 
                message = "Este endpoint requiere autenticación",
                userId = userId,
                email = email,
                roles = roles,
                timestamp = DateTime.UtcNow
            });
        }

        /// <summary>
        /// ?? Endpoint solo para administradores
        /// </summary>
        /// <remarks>
        /// Este endpoint está restringido únicamente a usuarios con el rol "Admin".
        /// Es útil para operaciones administrativas críticas.
        /// </remarks>
        /// <returns>Datos administrativos</returns>
        /// <response code="200">Acceso administrativo autorizado</response>
        /// <response code="401">Token no válido o requerido</response>
        /// <response code="403">Usuario no tiene rol de administrador</response>
        [HttpGet("admin-only")]
        [Authorize(Roles = "Admin")]
        [ProducesResponseType(200)]
        [ProducesResponseType(401)]
        [ProducesResponseType(403)]
        public IActionResult GetAdminOnlyData()
        {
            var userInfo = GetCurrentUserInfo();
            
            _logger.LogInformation("Admin endpoint accessed by user {UserId}", userInfo.UserId);
            
            return Ok(new { 
                message = "Este endpoint solo está disponible para administradores",
                userInfo = userInfo,
                adminFeatures = new[] { "User Management", "System Configuration", "Security Logs" },
                timestamp = DateTime.UtcNow
            });
        }

        /// <summary>
        /// ?? Endpoint para supervisores o administradores
        /// </summary>
        /// <remarks>
        /// Este endpoint está disponible para usuarios con roles "Admin" o "Supervisor".
        /// Demuestra autorización con múltiples roles permitidos.
        /// </remarks>
        /// <returns>Datos de gestión</returns>
        /// <response code="200">Acceso de gestión autorizado</response>
        /// <response code="401">Token no válido o requerido</response>
        /// <response code="403">Usuario no tiene rol de supervisor o administrador</response>
        [HttpGet("supervisor-or-admin")]
        [Authorize(Roles = "Admin,Supervisor")]
        [ProducesResponseType(200)]
        [ProducesResponseType(401)]
        [ProducesResponseType(403)]
        public IActionResult GetSupervisorOrAdminData()
        {
            var userInfo = GetCurrentUserInfo();
            
            return Ok(new { 
                message = "Este endpoint está disponible para supervisores y administradores",
                userInfo = userInfo,
                managementFeatures = new[] { "Team Management", "Report Generation", "User Oversight" },
                timestamp = DateTime.UtcNow
            });
        }

        /// <summary>
        /// ?? Endpoint usando política personalizada
        /// </summary>
        /// <remarks>
        /// Este endpoint utiliza la política "AnalystOrAbove" que permite acceso a 
        /// usuarios con roles Analista, Supervisor o Admin. Demuestra el uso de políticas personalizadas.
        /// </remarks>
        /// <returns>Datos para analistas y superiores</returns>
        /// <response code="200">Acceso de analista autorizado</response>
        /// <response code="401">Token no válido o requerido</response>
        /// <response code="403">Usuario no cumple con la política AnalystOrAbove</response>
        [HttpGet("analyst-or-above")]
        [Authorize(Policy = "AnalystOrAbove")]
        [ProducesResponseType(200)]
        [ProducesResponseType(401)]
        [ProducesResponseType(403)]
        public IActionResult GetAnalystOrAboveData()
        {
            var userInfo = GetCurrentUserInfo();
            
            return Ok(new { 
                message = "Este endpoint usa una política personalizada (AnalystOrAbove)",
                userInfo = userInfo,
                allowedRoles = new[] { "Admin", "Supervisor", "Analista" },
                policyName = "AnalystOrAbove",
                timestamp = DateTime.UtcNow
            });
        }

        /// <summary>
        /// ?? Crear datos sensibles (Solo administradores)
        /// </summary>
        /// <remarks>
        /// Endpoint para operaciones críticas que requieren nivel de administrador.
        /// Todas las acciones en este endpoint son registradas para auditoría.
        /// </remarks>
        /// <param name="data">Datos a crear (cualquier objeto JSON)</param>
        /// <returns>Confirmación de creación</returns>
        /// <response code="200">Datos sensibles creados exitosamente</response>
        /// <response code="401">Autenticación requerida</response>
        /// <response code="403">Rol de administrador requerido</response>
        /// <response code="400">Datos inválidos</response>
        [HttpPost("create-sensitive-data")]
        [Authorize(Roles = "Admin")]
        [ProducesResponseType(200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(401)]
        [ProducesResponseType(403)]
        public IActionResult CreateSensitiveData([FromBody] object data)
        {
            var userInfo = GetCurrentUserInfo();
            
            _logger.LogWarning("Sensitive data creation attempted by user {UserId} with email {Email}", 
                userInfo.UserId, userInfo.Email);
            
            return Ok(new { 
                message = "Datos sensibles creados exitosamente",
                createdBy = userInfo,
                auditId = Guid.NewGuid(),
                timestamp = DateTime.UtcNow
            });
        }

        /// <summary>
        /// ?? Acceso condicional a recurso específico
        /// </summary>
        /// <remarks>
        /// Este endpoint demuestra autorización condicional donde:
        /// - Administradores y supervisores pueden acceder a cualquier recurso
        /// - Otros usuarios solo pueden acceder si el ID coincide con su ID de usuario
        /// </remarks>
        /// <param name="id">ID del recurso a acceder</param>
        /// <returns>Datos del recurso si está autorizado</returns>
        /// <response code="200">Acceso al recurso autorizado</response>
        /// <response code="401">Autenticación requerida</response>
        /// <response code="403">Sin permisos para acceder a este recurso</response>
        [HttpGet("conditional-access/{id}")]
        [Authorize]
        [ProducesResponseType(200)]
        [ProducesResponseType(401)]
        [ProducesResponseType(403)]
        public IActionResult GetConditionalData(int id)
        {
            var userInfo = GetCurrentUserInfo();
            var isAdmin = User.IsInRole("Admin");
            var isSupervisor = User.IsInRole("Supervisor");
            
            // Lógica de autorización condicional
            if (!isAdmin && !isSupervisor && userInfo.UserId != id.ToString())
            {
                _logger.LogWarning("Unauthorized access attempt to resource {ResourceId} by user {UserId}", 
                    id, userInfo.UserId);
                return StatusCode(403, new { message = "No tienes permisos para acceder a este recurso" });
            }
            
            return Ok(new { 
                message = $"Acceso autorizado al recurso {id}",
                userInfo = userInfo,
                resourceId = id,
                accessLevel = isAdmin ? "Full Admin" : isSupervisor ? "Supervisor" : "Owner Only",
                timestamp = DateTime.UtcNow
            });
        }

        /// <summary>
        /// ?? Ver claims del usuario actual
        /// </summary>
        /// <remarks>
        /// Endpoint útil para debugging que muestra todos los claims del JWT token actual.
        /// Ayuda a entender qué información está disponible sobre el usuario autenticado.
        /// </remarks>
        /// <returns>Lista completa de claims del usuario</returns>
        /// <response code="200">Claims obtenidos exitosamente</response>
        /// <response code="401">Autenticación requerida</response>
        [HttpGet("user-claims")]
        [Authorize]
        [ProducesResponseType(200)]
        [ProducesResponseType(401)]
        public IActionResult GetUserClaims()
        {
            var claims = User.Claims.Select(c => new 
            { 
                Type = c.Type, 
                Value = c.Value,
                Description = GetClaimDescription(c.Type)
            }).ToArray();

            return Ok(new 
            { 
                message = "Claims del usuario actual",
                totalClaims = claims.Length,
                claims = claims,
                timestamp = DateTime.UtcNow
            });
        }

        /// <summary>
        /// ?? Listar usuarios del sistema (Solo administradores)
        /// </summary>
        /// <remarks>
        /// Endpoint administrativo para obtener la lista de usuarios del sistema.
        /// En un entorno real, esto consultaría la base de datos y podría incluir paginación.
        /// </remarks>
        /// <returns>Lista de usuarios del sistema</returns>
        /// <response code="200">Lista de usuarios obtenida exitosamente</response>
        /// <response code="401">Autenticación requerida</response>
        /// <response code="403">Rol de administrador requerido</response>
        [HttpGet("users")]
        [Authorize(Policy = "AdminOnly")]
        [ProducesResponseType(200)]
        [ProducesResponseType(401)]
        [ProducesResponseType(403)]
        public IActionResult GetUsers()
        {
            // En un escenario real, aquí consultarías la base de datos
            var mockUsers = new[]
            {
                new { Id = 1, Email = "admin@mdcrm.com", Role = "Admin", Status = "Active", LastLogin = DateTime.UtcNow.AddHours(-2) },
                new { Id = 2, Email = "supervisor@mdcrm.com", Role = "Supervisor", Status = "Active", LastLogin = DateTime.UtcNow.AddHours(-5) },
                new { Id = 3, Email = "analista@mdcrm.com", Role = "Analista", Status = "Active", LastLogin = DateTime.UtcNow.AddDays(-1) },
                new { Id = 4, Email = "usuario@mdcrm.com", Role = "Usuario", Status = "Inactive", LastLogin = DateTime.UtcNow.AddDays(-7) }
            };

            return Ok(new 
            { 
                message = "Lista de usuarios del sistema",
                totalUsers = mockUsers.Length,
                activeUsers = mockUsers.Count(u => u.Status == "Active"),
                users = mockUsers,
                requestedBy = GetCurrentUserInfo(),
                timestamp = DateTime.UtcNow
            });
        }

        /// <summary>
        /// ?? Actualizar perfil de usuario
        /// </summary>
        /// <remarks>
        /// Permite a los usuarios actualizar su propio perfil, o a los administradores 
        /// actualizar cualquier perfil. Demuestra autorización basada en propiedad y roles.
        /// </remarks>
        /// <param name="userId">ID del usuario a actualizar</param>
        /// <param name="profileData">Datos del perfil a actualizar</param>
        /// <returns>Confirmación de actualización</returns>
        /// <response code="200">Perfil actualizado exitosamente</response>
        /// <response code="401">Autenticación requerida</response>
        /// <response code="403">Sin permisos para actualizar este perfil</response>
        [HttpPut("profile/{userId}")]
        [Authorize]
        [ProducesResponseType(200)]
        [ProducesResponseType(401)]
        [ProducesResponseType(403)]
        public IActionResult UpdateProfile(int userId, [FromBody] object profileData)
        {
            var currentUserInfo = GetCurrentUserInfo();
            var isAdmin = User.IsInRole("Admin");
            
            // Solo admin puede actualizar perfiles de otros usuarios
            if (!isAdmin && currentUserInfo.UserId != userId.ToString())
            {
                _logger.LogWarning("Unauthorized profile update attempt: User {CurrentUserId} tried to update profile of user {TargetUserId}", 
                    currentUserInfo.UserId, userId);
                return StatusCode(403, new { message = "Solo puedes actualizar tu propio perfil" });
            }
            
            return Ok(new 
            { 
                message = $"Perfil del usuario {userId} actualizado exitosamente",
                updatedBy = currentUserInfo,
                targetUserId = userId,
                isAdminUpdate = isAdmin && currentUserInfo.UserId != userId.ToString(),
                timestamp = DateTime.UtcNow
            });
        }

        /// <summary>
        /// Obtener información del usuario actual desde los claims JWT
        /// </summary>
        /// <returns>Información estructurada del usuario autenticado</returns>
        private UserInfoResponse GetCurrentUserInfo()
        {
            return new UserInfoResponse
            {
                UserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
                Email = User.FindFirst(ClaimTypes.Email)?.Value,
                Name = User.FindFirst(ClaimTypes.Name)?.Value,
                FirstName = User.FindFirst("firstName")?.Value,
                LastName = User.FindFirst("lastName")?.Value,
                DocumentNumber = User.FindFirst("documentNumber")?.Value,
                Roles = User.FindAll(ClaimTypes.Role).Select(x => x.Value).ToArray(),
                IsAuthenticated = User.Identity?.IsAuthenticated ?? false
            };
        }

        /// <summary>
        /// Obtener descripción de un tipo de claim
        /// </summary>
        /// <param name="claimType">Tipo de claim</param>
        /// <returns>Descripción del claim</returns>
        private static string GetClaimDescription(string claimType)
        {
            return claimType switch
            {
                ClaimTypes.NameIdentifier => "Identificador único del usuario",
                ClaimTypes.Email => "Dirección de correo electrónico",
                ClaimTypes.Name => "Nombre de usuario",
                ClaimTypes.Role => "Rol del usuario en el sistema",
                "firstName" => "Primer nombre del usuario",
                "lastName" => "Apellido del usuario",
                "documentNumber" => "Número de documento",
                "jti" => "ID único del token JWT",
                "iat" => "Fecha de emisión del token",
                _ => "Claim personalizado"
            };
        }
    }
}