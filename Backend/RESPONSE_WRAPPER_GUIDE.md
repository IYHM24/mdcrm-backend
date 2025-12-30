# ?? ResponseWrapper - Filtro de Respuesta Estándar

## ? Implementación Completa

Se ha implementado exitosamente el **ResponseWrapper filter** que envuelve todas las respuestas de la API en el formato estándar solicitado:

```json
{
  "status": true/false,
  "code": 200/400/500/etc,
  "data": <response_data>,
  "errMsj": "mensaje de error si hay excepción"
}
```

---

## ?? Configuración

### **Registro Global**
El filtro se aplica automáticamente a **todos los controladores** a través del registro en `Program.cs`:

```csharp
builder.Services.AddControllers(options =>
{
    // Agregar el filtro ResponseWrapper globalmente
    options.Filters.Add<ResponseWrapper>();
});
```

### **Integración con Winston Logger**
- ? Logging automático de errores y respuestas exitosas
- ? Información contextual (userId, correlationId, path, method)
- ? Diferentes niveles según el tipo de evento

---

## ?? Ejemplos de Respuestas

### **? Respuesta Exitosa (200)**
```json
// Endpoint: GET /api/ResponseTest/success
{
  "status": true,
  "code": 200,
  "data": {
    "message": "Operación exitosa",
    "timestamp": "2024-12-11T15:30:00Z",
    "data": ["item1", "item2", "item3"]
  },
  "errMsj": null
}
```

### **? Recurso Creado (201)**
```json
// Endpoint: POST /api/ResponseTest/create
{
  "status": true,
  "code": 201,
  "data": {
    "id": 123,
    "data": { "nombre": "Nuevo recurso" },
    "created": "2024-12-11T15:30:00Z"
  },
  "errMsj": null
}
```

### **? Sin Contenido (204)**
```json
// Endpoint: DELETE /api/ResponseTest/delete/123
{
  "status": true,
  "code": 204,
  "data": null,
  "errMsj": null
}
```

### **? Error de Solicitud (400)**
```json
// Endpoint: GET /api/ResponseTest/bad-request
{
  "status": false,
  "code": 400,
  "data": null,
  "errMsj": "Los parámetros enviados son inválidos"
}
```

### **?? No Autorizado (401)**
```json
// Endpoint: GET /api/ResponseTest/unauthorized
{
  "status": false,
  "code": 401,
  "data": null,
  "errMsj": "Credenciales requeridas"
}
```

### **?? Prohibido (403)**
```json
// Endpoint: GET /api/ResponseTest/forbidden
{
  "status": false,
  "code": 403,
  "data": null,
  "errMsj": "Acceso prohibido"
}
```

### **? No Encontrado (404)**
```json
// Endpoint: GET /api/ResponseTest/not-found
{
  "status": false,
  "code": 404,
  "data": null,
  "errMsj": "Recurso no encontrado"
}
```

### **?? Excepción No Manejada (500)**
```json
// Endpoint: GET /api/ResponseTest/generic-exception
{
  "status": false,
  "code": 500,
  "data": null,
  "errMsj": "Algo salió terriblemente mal" // En desarrollo
  // "errMsj": "Ocurrió un error interno del servidor" // En producción
}
```

---

## ?? Endpoints de Prueba

Usa el controlador `ResponseTestController` para probar todas las funcionalidades:

### **? Respuestas Exitosas**
- `GET /api/ResponseTest/success` - Datos simples
- `POST /api/ResponseTest/create` - Creación de recurso
- `DELETE /api/ResponseTest/delete/{id}` - Sin contenido
- `GET /api/ResponseTest/complex-data` - Datos complejos

### **? Errores HTTP**
- `GET /api/ResponseTest/bad-request` - 400 Bad Request
- `GET /api/ResponseTest/unauthorized` - 401 Unauthorized
- `GET /api/ResponseTest/forbidden` - 403 Forbidden
- `GET /api/ResponseTest/not-found` - 404 Not Found
- `GET /api/ResponseTest/conflict` - 409 Conflict

### **?? Excepciones**
- `GET /api/ResponseTest/argument-exception` - ArgumentException ? 400
- `GET /api/ResponseTest/unauthorized-exception` - UnauthorizedAccessException ? 401
- `GET /api/ResponseTest/file-not-found-exception` - FileNotFoundException ? 404
- `GET /api/ResponseTest/generic-exception` - Exception ? 500

### **?? Respuestas Manuales**
- `GET /api/ResponseTest/manual-standard` - Usando StandardResponse
- `GET /api/ResponseTest/manual-error` - Error manual

---

## ?? Características del Filtro

### **?? Manejo Automático de Tipos**
El filtro reconoce y procesa automáticamente:

- ? `OkObjectResult` ? 200 con datos
- ? `CreatedResult` / `CreatedAtActionResult` ? 201 con datos
- ? `NoContentResult` ? 204 sin datos
- ? `BadRequestObjectResult` ? 400 con mensaje de error
- ? `UnauthorizedResult` / `UnauthorizedObjectResult` ? 401 con mensaje
- ? `ForbidResult` ? 403 con mensaje
- ? `NotFoundResult` / `NotFoundObjectResult` ? 404 con mensaje
- ? `ConflictObjectResult` ? 409 con mensaje
- ? `UnprocessableEntityObjectResult` ? 422 con mensaje

### **?? Manejo Inteligente de Excepciones**
Convierte automáticamente las excepciones no manejadas:

| Excepción | Status Code | Mensaje (Desarrollo) | Mensaje (Producción) |
|-----------|-------------|---------------------|---------------------|
| `ArgumentException` | 400 | Exception.Message | "Parámetros de solicitud inválidos" |
| `UnauthorizedAccessException` | 401 | Exception.Message | "No autorizado para realizar esta acción" |
| `FileNotFoundException` | 404 | Exception.Message | "Recurso no encontrado" |
| `InvalidOperationException` | 409 | Exception.Message | "Operación no válida en el estado actual" |
| `NotImplementedException` | 501 | Exception.Message | "Funcionalidad no implementada" |
| `TimeoutException` | 408 | Exception.Message | "La operación excedió el tiempo límite" |
| `Exception` (genérica) | 500 | Exception.Message | "Ocurrió un error interno del servidor" |

### **?? Extracción Inteligente de Mensajes**
- ? Extrae mensajes de `SerializableError` (errores de ModelState)
- ? Busca propiedades `message`, `Message` o `errMsj` en objetos
- ? Maneja strings directos
- ? Fallback a `ToString()` para otros tipos

### **?? Logging Integrado**
```csharp
// Para errores
winstonLogger?.Error("Exception in action: {errorMessage}", exception, new
{
    Path = context.HttpContext.Request.Path,
    Method = context.HttpContext.Request.Method,
    UserId = context.HttpContext.User?.FindFirst("sub")?.Value ?? "Anonymous",
    CorrelationId = context.HttpContext.Items["CorrelationId"]?.ToString()
});

// Para respuestas exitosas
winstonLogger?.Debug("Response wrapped successfully", new
{
    StatusCode = statusCode,
    Path = context.HttpContext.Request.Path,
    Method = context.HttpContext.Request.Method,
    UserId = context.HttpContext.User?.FindFirst("sub")?.Value ?? "Anonymous",
    HasData = data != null
});
```

---

## ??? Uso en Controladores

### **Uso Automático (Recomendado)**
Simplemente escribe tus controladores normalmente. El filtro se aplica automáticamente:

```csharp
[HttpGet("users")]
public async Task<IActionResult> GetUsers()
{
    var users = await _userService.GetAllAsync();
    return Ok(users); // Automáticamente envuelto
}

[HttpPost("users")]
public async Task<IActionResult> CreateUser([FromBody] CreateUserRequest request)
{
    if (!ModelState.IsValid)
        return BadRequest(ModelState); // Automáticamente envuelto
    
    var user = await _userService.CreateAsync(request);
    return Created($"/api/users/{user.Id}", user); // Automáticamente envuelto
}
```

### **Uso Manual (Opcional)**
También puedes usar `StandardResponse<T>` manualmente si lo prefieres:

```csharp
[HttpGet("manual")]
public IActionResult GetManual()
{
    var response = StandardResponse<object>.Success(new
    {
        message = "Datos obtenidos correctamente",
        count = 42
    });
    
    return Ok(response); // Será envuelto automáticamente
}

[HttpPost("manual-error")]
public IActionResult PostManualError()
{
    var response = StandardResponse<object>.Error("Algo salió mal", 422);
    return UnprocessableEntity(response); // Será envuelto automáticamente
}
```

---

## ?? Beneficios

### ? **Consistencia**
- Todas las respuestas de la API tienen el mismo formato
- Frontend puede confiar en la estructura estándar
- Facilita la creación de interceptors HTTP

### ? **Manejo de Errores Centralizado**
- Excepciones no manejadas se convierten automáticamente
- Logs detallados para debugging
- Mensajes apropiados según el ambiente

### ? **Flexibilidad**
- Funciona con cualquier tipo de ActionResult
- No requiere cambios en controladores existentes
- Permite uso manual con StandardResponse<T>

### ? **Observabilidad**
- Logging automático con Winston Logger
- Información contextual completa
- Trazabilidad con correlation IDs

---

## ?? Próximos Pasos

1. **Testear todos los endpoints** usando el ResponseTestController
2. **Verificar logs** en la consola durante las pruebas
3. **Personalizar mensajes** de error según necesidades del negocio
4. **Agregar validación** adicional si es necesario

## ?? ¡Listo para Usar!

El filtro **ResponseWrapper** está completamente implementado y activo. Todas las respuestas de tu API ahora siguen el formato estándar:

```json
{
  "status": boolean,
  "code": number,
  "data": any,
  "errMsj": string | null
}
```

¡Disfruta de tu API estandarizada! ??