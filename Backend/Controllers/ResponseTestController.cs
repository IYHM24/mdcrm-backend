using Microsoft.AspNetCore.Mvc;
using Backend.Filtros;

namespace Backend.Controllers
{
    /// <summary>
    /// Controlador de prueba para demostrar el funcionamiento del ResponseWrapper
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class ResponseTestController : ControllerBase
    {
        private readonly ILogger<ResponseTestController> _logger;

        public ResponseTestController(ILogger<ResponseTestController> logger)
        {
            _logger = logger;
        }

        /// <summary>
        /// ?? Respuesta exitosa - retorna datos simples
        /// </summary>
        /// <returns>Datos de prueba envueltos en el formato estándar</returns>
        [HttpGet("success")]
        public IActionResult GetSuccess()
        {
            var data = new
            {
                message = "Operación exitosa",
                timestamp = DateTime.UtcNow,
                data = new[] { "item1", "item2", "item3" }
            };

            return Ok(data);
        }

        /// <summary>
        /// ?? Respuesta de creación - Status 201
        /// </summary>
        /// <returns>Recurso creado con status 201</returns>
        [HttpPost("create")]
        public IActionResult Create([FromBody] object data)
        {
            var createdResource = new
            {
                id = 123,
                data = data,
                created = DateTime.UtcNow
            };

            return Created("/api/ResponseTest/123", createdResource);
        }

        /// <summary>
        /// ?? Respuesta sin contenido - Status 204
        /// </summary>
        /// <returns>No content response</returns>
        [HttpDelete("delete/{id}")]
        public IActionResult Delete(int id)
        {
            _logger.LogInformation("Deleting resource {Id}", id);
            return NoContent();
        }

        /// <summary>
        /// ?? Error 400 - BadRequest
        /// </summary>
        /// <returns>Bad request error envuelto</returns>
        [HttpGet("bad-request")]
        public IActionResult GetBadRequest()
        {
            return BadRequest("Los parámetros enviados son inválidos");
        }

        /// <summary>
        /// ?? Error 401 - Unauthorized  
        /// </summary>
        /// <returns>Unauthorized error envuelto</returns>
        [HttpGet("unauthorized")]
        public IActionResult GetUnauthorized()
        {
            return Unauthorized("Credenciales requeridas");
        }

        /// <summary>
        /// ?? Error 403 - Forbidden
        /// </summary>
        /// <returns>Forbidden error envuelto</returns>
        [HttpGet("forbidden")]
        public IActionResult GetForbidden()
        {
            return Forbid();
        }

        /// <summary>
        /// ? Error 404 - Not Found
        /// </summary>
        /// <returns>Not found error envuelto</returns>
        [HttpGet("not-found")]
        public IActionResult GetNotFound()
        {
            return NotFound("Recurso no encontrado");
        }

        /// <summary>
        /// ?? Error 409 - Conflict
        /// </summary>
        /// <returns>Conflict error envuelto</returns>
        [HttpGet("conflict")]
        public IActionResult GetConflict()
        {
            return Conflict("El recurso ya existe");
        }

        /// <summary>
        /// ?? Excepción no manejada - ArgumentException
        /// </summary>
        /// <returns>Exception convertida a response envuelto</returns>
        [HttpGet("argument-exception")]
        public IActionResult GetArgumentException()
        {
            throw new ArgumentException("Este es un argumento inválido");
        }

        /// <summary>
        /// ?? Excepción no manejada - UnauthorizedAccessException
        /// </summary>
        /// <returns>Exception convertida a response envuelto</returns>
        [HttpGet("unauthorized-exception")]
        public IActionResult GetUnauthorizedException()
        {
            throw new UnauthorizedAccessException("Acceso denegado por excepción");
        }

        /// <summary>
        /// ?? Excepción no manejada - FileNotFoundException
        /// </summary>
        /// <returns>Exception convertida a response envuelto</returns>
        [HttpGet("file-not-found-exception")]
        public IActionResult GetFileNotFoundException()
        {
            throw new FileNotFoundException("El archivo solicitado no existe");
        }

        /// <summary>
        /// ?? Excepción genérica - Exception
        /// </summary>
        /// <returns>Exception convertida a response envuelto</returns>
        [HttpGet("generic-exception")]
        public IActionResult GetGenericException()
        {
            throw new Exception("Algo salió terriblemente mal");
        }

        /// <summary>
        /// ?? Respuesta personalizada con StandardResponse
        /// </summary>
        /// <returns>Ejemplo usando el modelo StandardResponse</returns>
        [HttpGet("manual-standard")]
        public IActionResult GetManualStandard()
        {
            var response = StandardResponse<object>.Success(new
            {
                message = "Respuesta creada manualmente",
                items = new[] { 1, 2, 3, 4, 5 }
            });

            return Ok(response);
        }

        /// <summary>
        /// ?? Error personalizado con StandardResponse
        /// </summary>
        /// <returns>Error creado manualmente</returns>
        [HttpGet("manual-error")]
        public IActionResult GetManualError()
        {
            var response = StandardResponse<object>.Error("Error creado manualmente", 422);
            return UnprocessableEntity(response);
        }

        /// <summary>
        /// ?? Respuesta con datos complejos
        /// </summary>
        /// <returns>Objeto complejo envuelto</returns>
        [HttpGet("complex-data")]
        public IActionResult GetComplexData()
        {
            var complexData = new
            {
                user = new
                {
                    id = 1,
                    name = "Juan Pérez",
                    email = "juan@example.com",
                    profile = new
                    {
                        age = 30,
                        preferences = new[] { "tech", "sports", "music" }
                    }
                },
                metadata = new
                {
                    version = "1.0",
                    timestamp = DateTime.UtcNow,
                    source = "ResponseTestController",
                    requestId = Guid.NewGuid()
                },
                stats = new
                {
                    totalUsers = 1000,
                    activeUsers = 750,
                    newUsersToday = 45
                }
            };

            return Ok(complexData);
        }
    }
}