using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using EntityF;
using Models;
using System.Security.Claims;
using Backend.DTOs;

namespace Backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize] // Todos los endpoints requieren autenticación
    public class InformesController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly ILogger<InformesController> _logger;

        public InformesController(AppDbContext context, ILogger<InformesController> logger)
        {
            _context = context;
            _logger = logger;
        }

        /// <summary>
        /// Obtener todos los informes - Solo Admin y Supervisor
        /// </summary>
        [HttpGet]
        [Authorize(Roles = "Admin,Supervisor")]
        public async Task<ActionResult<IEnumerable<InformeModel>>> GetInformes()
        {
            try
            {
                var informes = await _context.Informes
                    .Include(i => i.CreatedByUser)
                    .Select(i => new 
                    {
                        i.Id,
                        i.Asegurado,
                        i.CC,
                        i.CreatedAt,
                        CreatedBy = i.CreatedByUser != null ? new 
                        {
                            i.CreatedByUser.Id,
                            i.CreatedByUser.FirstName,
                            i.CreatedByUser.LastName,
                            i.CreatedByUser.Email
                        } : null
                    })
                    .ToListAsync();

                _logger.LogInformation("User {UserId} retrieved {Count} informes", GetCurrentUserId(), informes.Count);

                return Ok(new 
                {
                    data = informes,
                    count = informes.Count,
                    requestedBy = GetCurrentUserInfo()
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving informes");
                return StatusCode(500, new { message = "Error al obtener informes" });
            }
        }

        /// <summary>
        /// Obtener informes del usuario actual - Todos los roles autenticados
        /// </summary>
        [HttpGet("my-informes")]
        public async Task<ActionResult<IEnumerable<InformeModel>>> GetMyInformes()
        {
            try
            {
                var userId = GetCurrentUserId();
                
                var informes = await _context.Informes
                    .Where(i => i.CreatedByUserId == userId)
                    .Select(i => new 
                    {
                        i.Id,
                        i.Asegurado,
                        i.CC,
                        i.CreatedAt
                    })
                    .ToListAsync();

                _logger.LogInformation("User {UserId} retrieved their own {Count} informes", userId, informes.Count);

                return Ok(new 
                {
                    data = informes,
                    count = informes.Count,
                    userId = userId
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving user's informes for user {UserId}", GetCurrentUserId());
                return StatusCode(500, new { message = "Error al obtener tus informes" });
            }
        }

        /// <summary>
        /// Obtener informe por ID con autorización condicional
        /// </summary>
        [HttpGet("{id}")]
        public async Task<ActionResult<InformeModel>> GetInforme(int id)
        {
            try
            {
                var informe = await _context.Informes
                    .Include(i => i.CreatedByUser)
                    .FirstOrDefaultAsync(i => i.Id == id);

                if (informe == null)
                {
                    return NotFound(new { message = "Informe no encontrado" });
                }

                var currentUserId = GetCurrentUserId();
                var isAdmin = User.IsInRole("Admin");
                var isSupervisor = User.IsInRole("Supervisor");

                // Solo el creador, admin o supervisor pueden ver el informe
                if (!isAdmin && !isSupervisor && informe.CreatedByUserId != currentUserId)
                {
                    _logger.LogWarning("Unauthorized access attempt to informe {InformeId} by user {UserId}", id, currentUserId);
                    return StatusCode(403, new { message = "No tienes permisos para ver este informe" });
                }

                _logger.LogInformation("User {UserId} accessed informe {InformeId}", currentUserId, id);

                return Ok(new 
                {
                    data = new 
                    {
                        informe.Id,
                        informe.Asegurado,
                        informe.CC,
                        informe.CreatedAt,
                        CreatedBy = informe.CreatedByUser != null ? new 
                        {
                            informe.CreatedByUser.Id,
                            informe.CreatedByUser.FirstName,
                            informe.CreatedByUser.LastName,
                            informe.CreatedByUser.Email
                        } : null
                    },
                    accessedBy = GetCurrentUserInfo()
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving informe {InformeId}", id);
                return StatusCode(500, new { message = "Error al obtener el informe" });
            }
        }

        /// <summary>
        /// Crear nuevo informe - Analista o superior
        /// </summary>
        [HttpPost]
        [Authorize(Policy = "AnalystOrAbove")]
        public async Task<ActionResult<InformeModel>> CreateInforme([FromBody] CreateInformeRequest request)
        {
            try
            {
                var currentUserId = GetCurrentUserId();
                
                var informe = new InformeModel
                {
                    Asegurado = request.Asegurado,
                    CC = request.CC,
                    CreatedAt = DateTime.UtcNow,
                    CreatedByUserId = currentUserId
                };

                _context.Informes.Add(informe);
                await _context.SaveChangesAsync();

                _logger.LogInformation("New informe created with ID {InformeId} by user {UserId}", informe.Id, currentUserId);

                // Cargar el informe creado con la relación del usuario
                await _context.Entry(informe)
                    .Reference(i => i.CreatedByUser)
                    .LoadAsync();

                return CreatedAtAction(
                    nameof(GetInforme), 
                    new { id = informe.Id }, 
                    new 
                    {
                        data = new 
                        {
                            informe.Id,
                            informe.Asegurado,
                            informe.CC,
                            informe.CreatedAt,
                            CreatedBy = new 
                            {
                                informe.CreatedByUser!.Id,
                                informe.CreatedByUser.FirstName,
                                informe.CreatedByUser.LastName,
                                informe.CreatedByUser.Email
                            }
                        },
                        message = "Informe creado exitosamente"
                    });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating informe for user {UserId}", GetCurrentUserId());
                return StatusCode(500, new { message = "Error al crear el informe" });
            }
        }

        /// <summary>
        /// Actualizar informe - Solo el creador, admin o supervisor
        /// </summary>
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateInforme(int id, [FromBody] UpdateInformeRequest request)
        {
            try
            {
                var informe = await _context.Informes.FindAsync(id);
                
                if (informe == null)
                {
                    return NotFound(new { message = "Informe no encontrado" });
                }

                var currentUserId = GetCurrentUserId();
                var isAdmin = User.IsInRole("Admin");
                var isSupervisor = User.IsInRole("Supervisor");

                // Solo el creador, admin o supervisor pueden actualizar el informe
                if (!isAdmin && !isSupervisor && informe.CreatedByUserId != currentUserId)
                {
                    _logger.LogWarning("Unauthorized update attempt on informe {InformeId} by user {UserId}", id, currentUserId);
                    return StatusCode(403, new { message = "No tienes permisos para actualizar este informe" });
                }

                // Actualizar campos
                informe.Asegurado = request.Asegurado ?? informe.Asegurado;
                informe.CC = request.CC ?? informe.CC;

                await _context.SaveChangesAsync();

                _logger.LogInformation("Informe {InformeId} updated by user {UserId}", id, currentUserId);

                return Ok(new 
                {
                    message = "Informe actualizado exitosamente",
                    updatedBy = GetCurrentUserInfo(),
                    updatedAt = DateTime.UtcNow
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating informe {InformeId} by user {UserId}", id, GetCurrentUserId());
                return StatusCode(500, new { message = "Error al actualizar el informe" });
            }
        }

        /// <summary>
        /// Eliminar informe - Solo Admin
        /// </summary>
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteInforme(int id)
        {
            try
            {
                var informe = await _context.Informes.FindAsync(id);
                
                if (informe == null)
                {
                    return NotFound(new { message = "Informe no encontrado" });
                }

                _context.Informes.Remove(informe);
                await _context.SaveChangesAsync();

                var currentUserId = GetCurrentUserId();
                _logger.LogWarning("Informe {InformeId} deleted by admin user {UserId}", id, currentUserId);

                return Ok(new 
                {
                    message = "Informe eliminado exitosamente",
                    deletedBy = GetCurrentUserInfo(),
                    deletedAt = DateTime.UtcNow
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting informe {InformeId} by user {UserId}", id, GetCurrentUserId());
                return StatusCode(500, new { message = "Error al eliminar el informe" });
            }
        }

        /// <summary>
        /// Obtener estadísticas de informes - Solo Supervisor y Admin
        /// </summary>
        [HttpGet("statistics")]
        [Authorize(Policy = "SupervisorOrAdmin")]
        public async Task<ActionResult> GetInformesStatistics()
        {
            try
            {
                var totalInformes = await _context.Informes.CountAsync();
                var informesThisMonth = await _context.Informes
                    .Where(i => i.CreatedAt.HasValue && 
                               i.CreatedAt.Value.Month == DateTime.Now.Month && 
                               i.CreatedAt.Value.Year == DateTime.Now.Year)
                    .CountAsync();

                var informesByUser = await _context.Informes
                    .Include(i => i.CreatedByUser)
                    .GroupBy(i => new { i.CreatedByUserId, i.CreatedByUser!.FirstName, i.CreatedByUser.LastName })
                    .Select(g => new 
                    {
                        UserId = g.Key.CreatedByUserId,
                        UserName = $"{g.Key.FirstName} {g.Key.LastName}",
                        Count = g.Count()
                    })
                    .OrderByDescending(x => x.Count)
                    .Take(10)
                    .ToListAsync();

                var currentUserId = GetCurrentUserId();
                _logger.LogInformation("Statistics requested by user {UserId}", currentUserId);

                return Ok(new 
                {
                    totalInformes = totalInformes,
                    informesThisMonth = informesThisMonth,
                    topUsers = informesByUser,
                    requestedBy = GetCurrentUserInfo(),
                    generatedAt = DateTime.UtcNow
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating statistics for user {UserId}", GetCurrentUserId());
                return StatusCode(500, new { message = "Error al generar estadísticas" });
            }
        }

        #region Helper Methods

        private int GetCurrentUserId()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? 
                             User.FindFirst("sub")?.Value ?? "0";
            return int.Parse(userIdClaim);
        }

        private UserInfoResponse GetCurrentUserInfo()
        {
            return new UserInfoResponse
            {
                UserId = GetCurrentUserId().ToString(),
                Email = User.FindFirst(ClaimTypes.Email)?.Value,
                Name = User.FindFirst(ClaimTypes.Name)?.Value,
                FirstName = User.FindFirst("firstName")?.Value,
                LastName = User.FindFirst("lastName")?.Value,
                Roles = User.FindAll(ClaimTypes.Role).Select(x => x.Value).ToArray(),
                IsAuthenticated = User.Identity?.IsAuthenticated ?? false
            };
        }

        #endregion
    }
}