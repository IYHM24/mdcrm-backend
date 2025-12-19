# MDCRM - Sistema de Autenticación JWT

## Descripción

Este proyecto implementa un sistema completo de autenticación JWT con ASP.NET Core Identity, incluyendo:

- Autenticación y autorización con JWT
- Roles y políticas personalizadas
- Middleware de logging de seguridad
- Protección contra ataques de fuerza bruta
- Refresh tokens
- Documentación Swagger con autenticación

## Configuración Inicial

### 1. Base de Datos

Asegúrate de que PostgreSQL esté ejecutándose y actualiza la cadena de conexión en `appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=mdcrm_db;Username=mdcrm;Password=mdcrmpass"
  }
}
```

### 2. Migraciones

```bash
# Desde el directorio Backend
dotnet ef migrations add InitialCreate --project ../EntityF
dotnet ef database update --project ../EntityF
```

### 3. Configuración JWT

La configuración JWT está en `appsettings.json`. **CAMBIA** la `SecretKey` en producción:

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

## Roles del Sistema

El sistema incluye 4 roles predefinidos:

1. **Admin** - Acceso completo al sistema
2. **Supervisor** - Gestión y supervisión
3. **Analista** - Creación y edición de contenido
4. **Usuario** - Solo lectura

## Usuario Inicial

Se crea automáticamente un usuario administrador:
- **Email**: admin@mdcrm.com
- **Contraseña**: Admin123!

## Uso de la API

### 1. Iniciar la aplicación

```bash
cd Backend
dotnet run
```

La API estará disponible en: `https://localhost:7261` (o el puerto configurado)

### 2. Acceder a Swagger

Ve a `https://localhost:7261` para ver la documentación interactiva de Swagger.

### 3. Autenticación

#### Registro de Usuario

```bash
POST /api/auth/register
Content-Type: application/json

{
  "email": "usuario@ejemplo.com",
  "password": "Password123!",
  "firstName": "Juan",
  "lastName": "Pérez",
  "documentNumber": "12345678",
  "role": "Usuario"
}
```

#### Login

```bash
POST /api/auth/login
Content-Type: application/json

{
  "email": "admin@mdcrm.com",
  "password": "Admin123!"
}
```

**Respuesta:**
```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "refreshToken": "base64-encoded-refresh-token",
  "expiresAt": "2024-01-15T10:30:00Z",
  "user": {
    "id": 1,
    "email": "admin@mdcrm.com",
    "firstName": "Administrador",
    "lastName": "Sistema",
    "documentNumber": "12345678",
    "isActive": true,
    "createdAt": "2024-01-15T09:30:00Z"
  },
  "roles": ["Admin"]
}
```

#### Usar el Token en Swagger

1. Copia el `accessToken` de la respuesta del login
2. En Swagger, haz clic en el botón "Authorize" (candado verde)
3. Ingresa: `Bearer tu-token-aquí`
4. Haz clic en "Authorize"

### 4. Refresh Token

```bash
POST /api/auth/refresh-token
Content-Type: application/json

{
  "refreshToken": "tu-refresh-token-aquí"
}
```

### 5. Logout

```bash
POST /api/auth/logout
Authorization: Bearer tu-token-aquí
Content-Type: application/json

{
  "refreshToken": "tu-refresh-token-aquí"
}
```

## Decoradores [Authorize]

### Ejemplos de Uso

```csharp
// Requiere autenticación (cualquier usuario logueado)
[Authorize]
public IActionResult GetProtectedData() { ... }

// Solo administradores
[Authorize(Roles = "Admin")]
public IActionResult AdminOnlyAction() { ... }

// Múltiples roles
[Authorize(Roles = "Admin,Supervisor")]
public IActionResult SupervisorOrAdminAction() { ... }

// Política personalizada
[Authorize(Policy = "AnalystOrAbove")]
public IActionResult AnalystAction() { ... }
```

### Políticas Personalizadas Disponibles

- `AdminOnly` - Solo administradores
- `SupervisorOrAdmin` - Supervisores y administradores
- `AnalystOrAbove` - Analistas, supervisores y administradores

### Autorización Condicional

```csharp
[HttpGet("{id}")]
[Authorize]
public async Task<IActionResult> GetResource(int id)
{
    var currentUserId = GetCurrentUserId();
    var isAdmin = User.IsInRole("Admin");
    
    // Lógica personalizada de autorización
    if (!isAdmin && !IsResourceOwner(id, currentUserId))
    {
        return Forbid("No tienes permisos para acceder a este recurso");
    }
    
    // ... resto de la lógica
}
```

## Endpoints de Ejemplo

### Públicos (sin autenticación)
- `GET /api/example/public` - Endpoint público

### Protegidos (requieren autenticación)
- `GET /api/example/protected` - Cualquier usuario autenticado
- `GET /api/example/admin-only` - Solo administradores
- `GET /api/example/supervisor-or-admin` - Supervisores y administradores
- `GET /api/example/analyst-or-above` - Analistas y superiores

### Informes (CRUD con autorización)
- `GET /api/informes` - Listar informes (Admin/Supervisor)
- `GET /api/informes/my-informes` - Mis informes (Usuario autenticado)
- `GET /api/informes/{id}` - Ver informe específico (Propietario/Admin/Supervisor)
- `POST /api/informes` - Crear informe (Analista+)
- `PUT /api/informes/{id}` - Actualizar informe (Propietario/Admin/Supervisor)
- `DELETE /api/informes/{id}` - Eliminar informe (Solo Admin)
- `GET /api/informes/statistics` - Estadísticas (Admin/Supervisor)

## Características de Seguridad

### 1. Middleware de Logging
- Registra todos los requests/responses
- Detecta patrones sospechosos
- Enmascara datos sensibles

### 2. Protección contra Fuerza Bruta
- Límite de intentos de login fallidos
- Bloqueo temporal de IPs
- Detección de ataques de enumeración

### 3. Gestión de Tokens
- Access tokens con expiración corta (60 min)
- Refresh tokens con expiración larga (30 días)
- Revocación de tokens
- Limpieza automática de tokens expirados

## Desarrollo y Testing

### Probar Endpoints

Usa Swagger UI o herramientas como Postman/cURL:

```bash
# Obtener token
curl -X POST "https://localhost:7261/api/auth/login" \
  -H "Content-Type: application/json" \
  -d '{"email": "admin@mdcrm.com", "password": "Admin123!"}'

# Usar token en request protegido
curl -X GET "https://localhost:7261/api/example/protected" \
  -H "Authorization: Bearer tu-token-aquí"
```

### Logs de Seguridad

Los logs incluyen información detallada para monitoreo:

- Intentos de login
- Requests fallidos
- Actividad sospechosa
- Bloqueos de IP
- Uso de endpoints privilegiados

## Producción

### Consideraciones de Seguridad

1. **Cambia la SecretKey** en `appsettings.Production.json`
2. **Configura HTTPS** apropiadamente
3. **Revisa los logs** regularmente
4. **Considera usar Azure Key Vault** para secrets
5. **Implementa rate limiting** adicional si es necesario

### Variables de Entorno

```bash
export JwtSettings__SecretKey="tu-clave-super-secreta-para-produccion"
export ConnectionStrings__DefaultConnection="tu-cadena-de-conexion-produccion"
```

## Solución de Problemas

### Error 401 Unauthorized
- Verifica que el token no haya expirado
- Asegúrate de incluir "Bearer " antes del token
- Verifica que el usuario tenga los roles necesarios

### Error 403 Forbidden
- El usuario está autenticado pero no tiene permisos
- Verifica los roles del usuario
- Revisa las políticas de autorización

### Error de validación de token
- Verifica que la SecretKey sea la misma en generación y validación
- Asegúrate de que el token no esté malformado

## API Reference

Para documentación completa de la API, visita `https://localhost:7261` cuando la aplicación esté ejecutándose.