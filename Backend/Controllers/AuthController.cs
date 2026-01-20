using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Models;
using Backend.Services;
using EntityF;
using System.Diagnostics;

namespace Backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly RoleManager<ApplicationRole> _roleManager;
        private readonly IJwtService _jwtService;
        private readonly AppDbContext _context;
        private readonly ILogger<AuthController> _logger;

        public AuthController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            RoleManager<ApplicationRole> roleManager,
            IJwtService jwtService,
            AppDbContext context,
            ILogger<AuthController> logger)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _roleManager = roleManager;
            _jwtService = jwtService;
            _context = context;
            _logger = logger;
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterModel model)
        {
            try
            {
                var user = new ApplicationUser
                {
                    UserName = model.Email,
                    Email = model.Email,
                    FirstName = model.FirstName,
                    LastName = model.LastName,
                    DocumentNumber = model.DocumentNumber,
                    CreatedAt = DateTime.UtcNow
                };

                var result = await _userManager.CreateAsync(user, model.Password);

                if (result.Succeeded)
                {
                    // Asignar rol por defecto
                    var roleToAssign = !string.IsNullOrEmpty(model.Role) ? model.Role : "Usuario";
                    if (await _roleManager.RoleExistsAsync(roleToAssign))
                    {
                        await _userManager.AddToRoleAsync(user, roleToAssign);
                    }

                    _logger.LogInformation("New user registered: {Email} with role {Role}", model.Email, roleToAssign);

                    return Ok(new { 
                        message = "Usuario creado exitosamente",
                        userId = user.Id,
                        email = user.Email
                    });
                }

                return BadRequest(new { 
                    message = "Error al crear usuario", 
                    errors = result.Errors.Select(e => e.Description) 
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during user registration for email {Email}", model.Email);
                return StatusCode(500, new { message = "Error interno del servidor" });
            }
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginModel model)
        {
            try
            {
                var user = await _userManager.FindByEmailAsync(model.Email);

                if (user == null || !user.IsActive)
                {
                    return Unauthorized(new { message = "Credenciales incorrectas" });
                }

                var result = await _signInManager.CheckPasswordSignInAsync(user, model.Password, lockoutOnFailure: true);

                if (result.Succeeded)
                {
                    var roles = await _userManager.GetRolesAsync(user);
                    
                    // Generar tokens
                    var accessToken = _jwtService.GenerateToken(user, roles);
                    var refreshToken = _jwtService.GenerateRefreshToken();
                    
                    // Guardar refresh token en la base de datos
                    var refreshTokenEntity = new RefreshToken
                    {
                        Token = refreshToken,
                        Expires = DateTime.UtcNow.AddDays(30), // 30 días
                        Created = DateTime.UtcNow,
                        CreatedByIp = GetClientIP(),
                        UserId = user.Id
                    };

                    _context.RefreshTokens.Add(refreshTokenEntity);
                    
                    // Limpiar tokens expirados del usuario
                    await CleanupExpiredTokens(user.Id);
                    
                    await _context.SaveChangesAsync();

                    _logger.LogInformation("User {Email} logged in successfully", model.Email);

                    return Ok(new AuthResponse
                    {
                        AccessToken = accessToken,
                        RefreshToken = refreshToken,
                        ExpiresAt = _jwtService.GetTokenExpiration(),
                        User = new UserInfo
                        {
                            Id = user.Id,
                            Email = user.Email ?? string.Empty,
                            FirstName = user.FirstName ?? string.Empty,
                            LastName = user.LastName ?? string.Empty,
                            DocumentNumber = user.DocumentNumber,
                            IsActive = user.IsActive,
                            CreatedAt = user.CreatedAt,
                            Avatar = user.Avatar
                        },
                        Roles = roles.ToArray()
                    });
                }

                if (result.IsLockedOut)
                {
                    _logger.LogWarning("User {Email} account is locked out", model.Email);
                    return Unauthorized(new { message = "Cuenta bloqueada. Intente más tarde." });
                }

                return Unauthorized(new { message = "Credenciales incorrectas" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during login for email {Email}", model.Email);
                return StatusCode(500, new { message = "Error interno del servidor" });
            }
        }

        [HttpPost("refresh-token")]
        public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenRequest request)
        {
            try
            {
                var refreshToken = await _context.RefreshTokens
                    .Include(rt => rt.User)
                    .FirstOrDefaultAsync(rt => rt.Token == request.RefreshToken);

                if (refreshToken == null || !refreshToken.IsActive)
                {
                    return Unauthorized(new { message = "Token de refresh inválido o expirado" });
                }

                // Revocar el token usado
                refreshToken.Revoked = DateTime.UtcNow;
                refreshToken.RevokedByIp = GetClientIP();

                var user = refreshToken.User;
                var roles = await _userManager.GetRolesAsync(user);

                // Generar nuevos tokens
                var newAccessToken = _jwtService.GenerateToken(user, roles);
                var newRefreshToken = _jwtService.GenerateRefreshToken();

                // Crear nuevo refresh token
                var newRefreshTokenEntity = new RefreshToken
                {
                    Token = newRefreshToken,
                    Expires = DateTime.UtcNow.AddDays(30),
                    Created = DateTime.UtcNow,
                    CreatedByIp = GetClientIP(),
                    UserId = user.Id
                };

                refreshToken.ReplacedByToken = newRefreshToken;
                _context.RefreshTokens.Add(newRefreshTokenEntity);
                
                await CleanupExpiredTokens(user.Id);
                await _context.SaveChangesAsync();

                _logger.LogInformation("Token refreshed for user {UserId}", user.Id);

                return Ok(new
                {
                    accessToken = newAccessToken,
                    refreshToken = newRefreshToken,
                    expiresAt = _jwtService.GetTokenExpiration()
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during token refresh");
                return StatusCode(500, new { message = "Error interno del servidor" });
            }
        }

        [HttpPost("revoke-token")]
        [Authorize]
        public async Task<IActionResult> RevokeToken([FromBody] RefreshTokenRequest? request = null)
        {
            try
            {
                var userId = int.Parse(User.FindFirst("sub")?.Value ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "0");
                
                if (!string.IsNullOrEmpty(request?.RefreshToken))
                {
                    // Revocar token específico
                    var refreshToken = await _context.RefreshTokens
                        .FirstOrDefaultAsync(rt => rt.Token == request.RefreshToken && rt.UserId == userId);

                    if (refreshToken == null)
                    {
                        return NotFound(new { message = "Token no encontrado" });
                    }

                    refreshToken.Revoked = DateTime.UtcNow;
                    refreshToken.RevokedByIp = GetClientIP();
                }
                else
                {
                    // Revocar todos los tokens del usuario
                    var userTokens = await _context.RefreshTokens
                        .Where(rt => rt.UserId == userId && rt.IsActive)
                        .ToListAsync();

                    foreach (var token in userTokens)
                    {
                        token.Revoked = DateTime.UtcNow;
                        token.RevokedByIp = GetClientIP();
                    }
                }

                await _context.SaveChangesAsync();

                _logger.LogInformation("Refresh tokens revoked for user {UserId}", userId);

                return Ok(new { message = "Token(s) revocado(s) exitosamente" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during token revocation");
                return StatusCode(500, new { message = "Error interno del servidor" });
            }
        }

        [HttpPost("logout")]
        [Authorize]
        public async Task<IActionResult> Logout([FromBody] RefreshTokenRequest? request = null)
        {
            try
            {
                var userId = int.Parse(User.FindFirst("sub")?.Value ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "0");
                
                // Revocar refresh tokens si se proporciona
                if (!string.IsNullOrEmpty(request?.RefreshToken))
                {
                    var refreshToken = await _context.RefreshTokens
                        .FirstOrDefaultAsync(rt => rt.Token == request.RefreshToken && rt.UserId == userId);

                    if (refreshToken != null && refreshToken.IsActive)
                    {
                        refreshToken.Revoked = DateTime.UtcNow;
                        refreshToken.RevokedByIp = GetClientIP();
                        await _context.SaveChangesAsync();
                        
                        _logger.LogInformation("Refresh token revoked during logout for user {UserId}", userId);
                    }
                }
                else
                {
                    // Revocar todos los tokens activos del usuario si no se proporciona un token específico
                    var userTokens = await _context.RefreshTokens
                        .Where(rt => rt.UserId == userId && rt.IsActive)
                        .ToListAsync();

                    foreach (var token in userTokens)
                    {
                        token.Revoked = DateTime.UtcNow;
                        token.RevokedByIp = GetClientIP();
                    }
                    
                    if (userTokens.Any())
                    {
                        await _context.SaveChangesAsync();
                        _logger.LogInformation("All refresh tokens revoked during logout for user {UserId}", userId);
                    }
                }

                // Sign out del contexto de ASP.NET Identity (aunque en JWT no es estrictamente necesario)
                await _signInManager.SignOutAsync();

                _logger.LogInformation("User {UserId} logged out successfully", userId);

                return Ok(new { message = "Logout exitoso" });
            }
            catch (FormatException)
            {
                _logger.LogWarning("Invalid user ID format during logout");
                return BadRequest(new { message = "Token de usuario inválido" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during logout");
                return StatusCode(500, new { message = "Error interno del servidor" });
            }
        }

        [HttpGet("me")]
        [Authorize]
        public async Task<IActionResult> GetCurrentUser()
        {
            try
            {
                var userId = int.Parse(User.FindFirst("sub")?.Value ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "0");
                var user = await _userManager.FindByIdAsync(userId.ToString());

                if (user == null)
                {
                    return NotFound(new { message = "Usuario no encontrado" });
                }

                var roles = await _userManager.GetRolesAsync(user);

                return Ok(new UserInfo
                {
                    Id = user.Id,
                    Email = user.Email ?? string.Empty,
                    FirstName = user.FirstName ?? string.Empty,
                    LastName = user.LastName ?? string.Empty,
                    DocumentNumber = user.DocumentNumber,
                    IsActive = user.IsActive,
                    CreatedAt = user.CreatedAt
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting current user info");
                return StatusCode(500, new { message = "Error interno del servidor" });
            }
        }

        private async Task CleanupExpiredTokens(int userId)
        {
            var expiredTokens = await _context.RefreshTokens
                .Where(rt => rt.UserId == userId && rt.Expires < DateTime.UtcNow)
                .ToListAsync();

            if (expiredTokens.Any())
            {
                _context.RefreshTokens.RemoveRange(expiredTokens);
                _logger.LogInformation("Cleaned up {Count} expired tokens for user {UserId}", expiredTokens.Count, userId);
            }
        }

        private string GetClientIP()
        {
            var forwardedFor = Request.Headers["X-Forwarded-For"].FirstOrDefault();
            if (!string.IsNullOrEmpty(forwardedFor))
            {
                return forwardedFor.Split(',')[0].Trim();
            }

            var realIP = Request.Headers["X-Real-IP"].FirstOrDefault();
            if (!string.IsNullOrEmpty(realIP))
            {
                return realIP;
            }

            return HttpContext.Connection.RemoteIpAddress?.ToString() ?? "Unknown";
        }
    }
}