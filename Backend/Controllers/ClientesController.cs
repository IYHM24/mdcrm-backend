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
    [Authorize]
    public class ClientesController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly ILogger<ClientesController> _logger;

        public ClientesController(AppDbContext context, ILogger<ClientesController> logger)
        {
            _context = context;
            _logger = logger;
        }

        /// <summary>
        /// Obtener todos los clientes - Solo Admin y Supervisor
        /// </summary>
        [HttpGet]
        [Authorize(Roles = "Admin,Supervisor")]
        public async Task<ActionResult<IEnumerable<ClienteModel>>> GetClientes()
        {
            try
            {
                var clientes = await _context.Clientes
                    .Select(c => new 
                    {
                        c.Id,
                        c.Nombre,
                        c.Apellido,
                        c.Identificacion,
                        c.Tipo_Identificacion,
                        c.Celular,
                        c.Correo,
                        c.Celular_Alterno,
                        c.Observacion,
                        c.CreatedAt,
                        c.UpdatedAt
                    })
                    .ToListAsync();

                _logger.LogInformation("User {UserId} retrieved {Count} clientes", GetCurrentUserId(), clientes.Count);

                return Ok(new 
                {
                    data = clientes,
                    count = clientes.Count,
                    requestedBy = GetCurrentUserInfo()
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving clientes");
                return StatusCode(500, new { message = "Error al obtener clientes" });
            }
        }

        /// <summary>
        /// Obtener cliente por ID - Todos los roles autenticados
        /// </summary>
        [HttpGet("{id}")]
        public async Task<ActionResult<ClienteModel>> GetCliente(int id)
        {
            try
            {
                var cliente = await _context.Clientes
                    .FirstOrDefaultAsync(c => c.Id == id);

                if (cliente == null)
                {
                    return NotFound(new { message = "Cliente no encontrado" });
                }

                _logger.LogInformation("User {UserId} accessed cliente {ClienteId}", GetCurrentUserId(), id);

                return Ok(new 
                {
                    data = new 
                    {
                        cliente.Id,
                        cliente.Nombre,
                        cliente.Apellido,
                        cliente.Identificacion,
                        cliente.Tipo_Identificacion,
                        cliente.Celular,
                        cliente.Correo,
                        cliente.Celular_Alterno,
                        cliente.Observacion,
                        cliente.CreatedAt,
                        cliente.UpdatedAt
                    },
                    accessedBy = GetCurrentUserInfo()
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving cliente {ClienteId}", id);
                return StatusCode(500, new { message = "Error al obtener el cliente" });
            }
        }

        /// <summary>
        /// Buscar cliente por identificación - Todos los roles autenticados
        /// </summary>
        [HttpGet("buscar/{identificacion}")]
        public async Task<ActionResult<ClienteModel>> BuscarClientePorIdentificacion(string identificacion)
        {
            try
            {
                var cliente = await _context.Clientes
                    .FirstOrDefaultAsync(c => c.Identificacion == identificacion);

                if (cliente == null)
                {
                    return NotFound(new { message = "Cliente no encontrado" });
                }

                _logger.LogInformation("User {UserId} searched cliente by identificacion {Identificacion}", GetCurrentUserId(), identificacion);

                return Ok(new 
                {
                    data = new 
                    {
                        cliente.Id,
                        cliente.Nombre,
                        cliente.Apellido,
                        cliente.Identificacion,
                        cliente.Tipo_Identificacion,
                        cliente.Celular,
                        cliente.Correo,
                        cliente.Celular_Alterno,
                        cliente.Observacion,
                        cliente.CreatedAt,
                        cliente.UpdatedAt
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching cliente by identificacion {Identificacion}", identificacion);
                return StatusCode(500, new { message = "Error al buscar el cliente" });
            }
        }

        /// <summary>
        /// Crear nuevo cliente - Analista o superior
        /// </summary>
        [HttpPost]
        [Authorize(Policy = "AnalystOrAbove")]
        public async Task<ActionResult<ClienteModel>> CreateCliente([FromBody] CreateClienteRequest request)
        {
            try
            {
                // Validar que no exista un cliente con la misma identificación
                var existeCliente = await _context.Clientes
                    .AnyAsync(c => c.Identificacion == request.Identificacion);

                if (existeCliente)
                {
                    return BadRequest(new { message = "Ya existe un cliente con esta identificación" });
                }

                var cliente = new ClienteModel
                {
                    Nombre = request.Nombre,
                    Apellido = request.Apellido,
                    Identificacion = request.Identificacion,
                    Tipo_Identificacion = request.Tipo_Identificacion,
                    Celular = request.Celular,
                    Correo = request.Correo,
                    Celular_Alterno = request.Celular_Alterno,
                    Observacion = request.Observacion,
                    CreatedAt = DateTime.UtcNow
                };

                _context.Clientes.Add(cliente);
                await _context.SaveChangesAsync();

                _logger.LogInformation("New cliente created with ID {ClienteId} by user {UserId}", cliente.Id, GetCurrentUserId());

                return CreatedAtAction(
                    nameof(GetCliente), 
                    new { id = cliente.Id }, 
                    new 
                    {
                        data = new 
                        {
                            cliente.Id,
                            cliente.Nombre,
                            cliente.Apellido,
                            cliente.Identificacion,
                            cliente.Tipo_Identificacion,
                            cliente.Celular,
                            cliente.Correo,
                            cliente.Celular_Alterno,
                            cliente.Observacion,
                            cliente.CreatedAt
                        },
                        message = "Cliente creado exitosamente",
                        createdBy = GetCurrentUserInfo()
                    });
            }
            catch (DbUpdateException ex) when (ex.InnerException?.Message.Contains("IX_Clientes_Identificacion_Unique") == true)
            {
                _logger.LogWarning("Duplicate identificacion attempt: {Identificacion}", request.Identificacion);
                return BadRequest(new { message = "Ya existe un cliente con esta identificación" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating cliente for user {UserId}", GetCurrentUserId());
                return StatusCode(500, new { message = "Error al crear el cliente" });
            }
        }

        /// <summary>
        /// Actualizar cliente - Analista o superior
        /// </summary>
        [HttpPut("{id}")]
        [Authorize(Policy = "AnalystOrAbove")]
        public async Task<IActionResult> UpdateCliente(int id, [FromBody] UpdateClienteRequest request)
        {
            try
            {
                var cliente = await _context.Clientes.FindAsync(id);
                
                if (cliente == null)
                {
                    return NotFound(new { message = "Cliente no encontrado" });
                }

                // Si se está actualizando la identificación, verificar que no exista
                if (!string.IsNullOrEmpty(request.Identificacion) && request.Identificacion != cliente.Identificacion)
                {
                    var existeCliente = await _context.Clientes
                        .AnyAsync(c => c.Identificacion == request.Identificacion && c.Id != id);

                    if (existeCliente)
                    {
                        return BadRequest(new { message = "Ya existe un cliente con esta identificación" });
                    }
                }

                // Actualizar campos
                cliente.Nombre = request.Nombre ?? cliente.Nombre;
                cliente.Apellido = request.Apellido ?? cliente.Apellido;
                cliente.Identificacion = request.Identificacion ?? cliente.Identificacion;
                cliente.Tipo_Identificacion = request.Tipo_Identificacion ?? cliente.Tipo_Identificacion;
                cliente.Celular = request.Celular ?? cliente.Celular;
                cliente.Correo = request.Correo ?? cliente.Correo;
                cliente.Celular_Alterno = request.Celular_Alterno ?? cliente.Celular_Alterno;
                cliente.Observacion = request.Observacion ?? cliente.Observacion;
                cliente.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                _logger.LogInformation("Cliente {ClienteId} updated by user {UserId}", id, GetCurrentUserId());

                return Ok(new 
                {
                    message = "Cliente actualizado exitosamente",
                    data = new 
                    {
                        cliente.Id,
                        cliente.Nombre,
                        cliente.Apellido,
                        cliente.Identificacion,
                        cliente.Tipo_Identificacion,
                        cliente.Celular,
                        cliente.Correo,
                        cliente.Celular_Alterno,
                        cliente.Observacion,
                        cliente.UpdatedAt
                    },
                    updatedBy = GetCurrentUserInfo()
                });
            }
            catch (DbUpdateException ex) when (ex.InnerException?.Message.Contains("IX_Clientes_Identificacion_Unique") == true)
            {
                _logger.LogWarning("Duplicate identificacion attempt during update: {Identificacion}", request.Identificacion);
                return BadRequest(new { message = "Ya existe un cliente con esta identificación" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating cliente {ClienteId} by user {UserId}", id, GetCurrentUserId());
                return StatusCode(500, new { message = "Error al actualizar el cliente" });
            }
        }

        /// <summary>
        /// Eliminar cliente - Solo Admin
        /// </summary>
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteCliente(int id)
        {
            try
            {
                var cliente = await _context.Clientes
                    .Include(c => c.Informes)
                    .FirstOrDefaultAsync(c => c.Id == id);
                
                if (cliente == null)
                {
                    return NotFound(new { message = "Cliente no encontrado" });
                }

                // Verificar si tiene informes asociados
                if (cliente.Informes != null && cliente.Informes.Any())
                {
                    return BadRequest(new 
                    { 
                        message = "No se puede eliminar el cliente porque tiene informes asociados",
                        informesCount = cliente.Informes.Count
                    });
                }

                _context.Clientes.Remove(cliente);
                await _context.SaveChangesAsync();

                var currentUserId = GetCurrentUserId();
                _logger.LogWarning("Cliente {ClienteId} deleted by admin user {UserId}", id, currentUserId);

                return Ok(new 
                {
                    message = "Cliente eliminado exitosamente",
                    deletedBy = GetCurrentUserInfo(),
                    deletedAt = DateTime.UtcNow
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting cliente {ClienteId} by user {UserId}", id, GetCurrentUserId());
                return StatusCode(500, new { message = "Error al eliminar el cliente" });
            }
        }

        /// <summary>
        /// Obtener informes de un cliente - Admin, Supervisor o Analista
        /// </summary>
        [HttpGet("{id}/informes")]
        [Authorize(Policy = "AnalystOrAbove")]
        public async Task<ActionResult> GetClienteInformes(int id)
        {
            try
            {
                var cliente = await _context.Clientes
                    .Include(c => c.Informes)!
                    .ThenInclude(i => i.CreatedByUser)
                    .FirstOrDefaultAsync(c => c.Id == id);

                if (cliente == null)
                {
                    return NotFound(new { message = "Cliente no encontrado" });
                }

                var informesList = cliente.Informes?.Select(i => new 
                {
                    i.Id,
                    i.Asegurado,
                    i.CC,
                    i.Poliza,
                    i.Prima,
                    i.CreatedAt,
                    CreatedBy = i.CreatedByUser != null ? new 
                    {
                        i.CreatedByUser.Id,
                        i.CreatedByUser.FirstName,
                        i.CreatedByUser.LastName
                    } : null
                }).ToList();

                _logger.LogInformation("User {UserId} retrieved informes for cliente {ClienteId}", GetCurrentUserId(), id);

                return Ok(new 
                {
                    cliente = new 
                    {
                        cliente.Id,
                        cliente.Nombre,
                        cliente.Apellido,
                        cliente.Identificacion
                    },
                    informes = informesList as object,
                    count = informesList?.Count ?? 0
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving informes for cliente {ClienteId}", id);
                return StatusCode(500, new { message = "Error al obtener los informes del cliente" });
            }
        }

        /// <summary>
        /// Obtener estadísticas de clientes - Solo Supervisor y Admin
        /// </summary>
        [HttpGet("statistics")]
        [Authorize(Policy = "SupervisorOrAdmin")]
        public async Task<ActionResult> GetClientesStatistics()
        {
            try
            {
                var totalClientes = await _context.Clientes.CountAsync();
                var clientesThisMonth = await _context.Clientes
                    .Where(c => c.CreatedAt.HasValue && 
                               c.CreatedAt.Value.Month == DateTime.Now.Month && 
                               c.CreatedAt.Value.Year == DateTime.Now.Year)
                    .CountAsync();

                var clientesConInformes = await _context.Clientes
                    .Include(c => c.Informes)
                    .Where(c => c.Informes != null && c.Informes.Any())
                    .CountAsync();

                var topClientesPorInformes = await _context.Clientes
                    .Include(c => c.Informes)
                    .Where(c => c.Informes != null && c.Informes.Any())
                    .Select(c => new 
                    {
                        c.Id,
                        NombreCompleto = $"{c.Nombre} {c.Apellido}",
                        c.Identificacion,
                        InformesCount = c.Informes!.Count
                    })
                    .OrderByDescending(x => x.InformesCount)
                    .Take(10)
                    .ToListAsync();

                var currentUserId = GetCurrentUserId();
                _logger.LogInformation("Cliente statistics requested by user {UserId}", currentUserId);

                return Ok(new 
                {
                    totalClientes = totalClientes,
                    clientesThisMonth = clientesThisMonth,
                    clientesConInformes = clientesConInformes,
                    clientesSinInformes = totalClientes - clientesConInformes,
                    topClientesPorInformes = topClientesPorInformes,
                    requestedBy = GetCurrentUserInfo(),
                    generatedAt = DateTime.UtcNow
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating cliente statistics for user {UserId}", GetCurrentUserId());
                return StatusCode(500, new { message = "Error al generar estadísticas de clientes" });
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
