# Guía Rápida - JWT y Decoradores [Authorize]

## ?? Estado Actual

? **JWT está completamente implementado y funcionando**  
? **Decoradores [Authorize] están habilitados**  
? **Sistema compila sin errores**  
? **Middleware de seguridad activo**  

## ?? Resumen de Implementación

### 1. Autenticación JWT
- ? Generación de access tokens (60 min)
- ? Refresh tokens (30 días)  
- ? Revocación de tokens
- ? Validación automática de tokens

### 2. Autorización con Decoradores
- ? `[Authorize]` - Usuario autenticado
- ? `[Authorize(Roles = "Admin")]` - Solo administradores
- ? `[Authorize(Roles = "Admin,Supervisor")]` - Múltiples roles
- ? `[Authorize(Policy = "AnalystOrAbove")]` - Políticas personalizadas

### 3. Sistema de Roles
- **Admin** - Acceso completo
- **Supervisor** - Gestión y supervisión  
- **Analista** - Creación y edición
- **Usuario** - Solo lectura

### 4. Características de Seguridad
- ? Middleware de logging de seguridad
- ? Protección contra fuerza bruta
- ? Detección de IPs sospechosas
- ? Enmascarado de datos sensibles

## ?? Cómo Usar

### Paso 1: Iniciar la aplicación
```bash
cd Backend
dotnet run
```

### Paso 2: Acceder a Swagger
Abre: `https://localhost:7261`

### Paso 3: Autenticarte
1. **Login** con: `admin@mdcrm.com` / `Admin123!`
2. **Copiar** el `accessToken` de la respuesta
3. **Click** en "Authorize" en Swagger  
4. **Ingresar**: `Bearer tu-token-aquí`

### Paso 4: Probar Endpoints
Todos los controladores ya tienen ejemplos funcionales:

#### ?? Endpoints Públicos
- `GET /api/example/public`

#### ?? Endpoints Protegidos
- `GET /api/example/protected` - Cualquier usuario
- `GET /api/example/admin-only` - Solo Admin
- `GET /api/example/supervisor-or-admin` - Admin/Supervisor
- `GET /api/example/analyst-or-above` - Analista+

#### ?? CRUD de Informes (Con Autorización)
- `GET /api/informes` - Ver todos (Admin/Supervisor)
- `GET /api/informes/my-informes` - Ver míos (Todos)
- `POST /api/informes` - Crear (Analista+)
- `PUT /api/informes/{id}` - Editar (Propietario/Admin/Supervisor)
- `DELETE /api/informes/{id}` - Eliminar (Solo Admin)

## ?? Ejemplos de Código

### Decorador Básico
```csharp
[HttpGet("data")]
[Authorize] // Requiere usuario autenticado
public IActionResult GetData()
{
    return Ok("Datos protegidos");
}
```

### Solo Administradores
```csharp
[HttpPost("admin-action")]
[Authorize(Roles = "Admin")]
public IActionResult AdminAction()
{
    return Ok("Solo admins pueden ver esto");
}
```

### Múltiples Roles
```csharp
[HttpGet("management")]
[Authorize(Roles = "Admin,Supervisor")]
public IActionResult ManagementData()
{
    return Ok("Para Admin y Supervisor");
}
```

### Política Personalizada
```csharp
[HttpPost("create")]
[Authorize(Policy = "AnalystOrAbove")]
public IActionResult CreateContent()
{
    return Ok("Para Analista, Supervisor y Admin");
}
```

### Autorización Condicional
```csharp
[HttpGet("resource/{id}")]
[Authorize]
public IActionResult GetResource(int id)
{
    var currentUserId = GetCurrentUserId();
    var isAdmin = User.IsInRole("Admin");
    
    // Lógica personalizada
    if (!isAdmin && !IsOwner(id, currentUserId))
    {
        return StatusCode(403, new { message = "Sin permisos" });
    }
    
    return Ok($"Recurso {id}");
}
```

### Obtener Información del Usuario
```csharp
private UserInfoResponse GetCurrentUserInfo()
{
    return new UserInfoResponse
    {
        UserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
        Email = User.FindFirst(ClaimTypes.Email)?.Value,
        Roles = User.FindAll(ClaimTypes.Role).Select(x => x.Value).ToArray(),
        IsAuthenticated = User.Identity?.IsAuthenticated ?? false
    };
}
```

## ?? Configuración Actual

### JWT Settings (appsettings.json)
```json
{
  "JwtSettings": {
    "SecretKey": "YourSuperSecretKeyThatShouldBeAtLeast32CharactersLongForHS256Algorithm!",
    "Issuer": "mdcrm-api",
    "Audience": "mdcrm-client",
    "ExpiryInMinutes": 60
  }
}
```

### Políticas Definidas
```csharp
// En Program.cs
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => 
        policy.RequireRole("Admin"));
    options.AddPolicy("SupervisorOrAdmin", policy => 
        policy.RequireRole("Admin", "Supervisor"));
    options.AddPolicy("AnalystOrAbove", policy => 
        policy.RequireRole("Admin", "Supervisor", "Analista"));
});
```

## ??? Características de Seguridad Activas

### Middleware de Logging
- ?? Log de todos los requests/responses
- ?? Detección de actividad sospechosa  
- ?? Enmascarado de datos sensibles
- ?? Correlación de eventos

### Protección Brute Force
- ?? Bloqueo después de 5 intentos fallidos
- ? Bloqueo temporal de 30 minutos
- ?? Detección de patrones de ataque
- ?? Limpieza automática de datos

## ?? Próximos Pasos

1. **Crear más controladores** usando los mismos patrones
2. **Agregar validaciones** en los DTOs
3. **Implementar paginación** en endpoints de listado
4. **Añadir más políticas** según necesidades del negocio
5. **Configurar notificaciones** de seguridad

## ?? Solución de Problemas

### Token Expirado (401)
- Usar endpoint `/api/auth/refresh-token`
- Verificar que el token no esté malformado

### Sin Permisos (403) 
- Verificar roles del usuario con `/api/auth/me`
- Confirmar que el endpoint permite el rol actual

### Error de Login
- Verificar credenciales: `admin@mdcrm.com` / `Admin123!`
- Revisar logs del middleware de seguridad

## ? Checklist Completado

- [x] JWT implementado y funcional
- [x] Decoradores [Authorize] habilitados  
- [x] Sistema de roles configurado
- [x] Políticas personalizadas creadas
- [x] Middleware de seguridad activo
- [x] Swagger con autenticación JWT
- [x] Ejemplos funcionales creados
- [x] Documentación completa
- [x] Sistema compilando sin errores
- [x] Usuario admin inicial creado

**?? ¡El sistema JWT está completamente implementado y listo para usar!**