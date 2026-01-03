using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Backend.Logging;
using System.Linq;

namespace Backend.Filtros
{
    /// <summary>
    /// Filtro que envuelve todas las respuestas de los controladores en un formato estándar
    /// {status: true/false, code: 200/400/500, data: response, errMsj: error message}
    /// </summary>
    public class ResponseWrapper : ActionFilterAttribute
    {
        public override void OnActionExecuted(ActionExecutedContext context)
        {
            // Obtener servicios del contenedor
            var logger = context.HttpContext.RequestServices.GetService<ILogger<ResponseWrapper>>();
            var winstonLogger = context.HttpContext.RequestServices.GetService<IWinstonLogger>();
            
            try
            {
                if (context.Exception != null)
                {
                    // Manejar excepción
                    HandleException(context, logger, winstonLogger);
                }
                else if (context.Result != null)
                {
                    // Envolver respuesta exitosa
                    WrapSuccessResponse(context, logger, winstonLogger);
                }
            }
            catch (Exception ex)
            {
                // Fallback en caso de error en el filtro mismo
                logger?.LogError(ex, "Error in ResponseWrapper filter");
                
                context.Result = new JsonResult(new
                {
                    status = false,
                    code = 500,
                    data = (object?)null,
                    errMsj = "Error interno en el procesamiento de la respuesta"
                })
                {
                    StatusCode = 500
                };
                
                context.ExceptionHandled = true;
            }

            base.OnActionExecuted(context);
        }

        private void HandleException(ActionExecutedContext context, ILogger<ResponseWrapper>? logger, IWinstonLogger? winstonLogger)
        {
            var exception = context.Exception!;
            var statusCode = GetStatusCodeFromException(exception);
            var errorMessage = GetErrorMessage(exception);

            // Log de error con Winston
            logger?.LogError(exception, "Exception caught by ResponseWrapper: {Message}", errorMessage);
            winstonLogger?.Error($"Exception in action: {errorMessage}", exception, new
            {
                Path = context.HttpContext.Request.Path,
                Method = context.HttpContext.Request.Method,
                UserId = context.HttpContext.User?.FindFirst("sub")?.Value ?? "Anonymous",
                CorrelationId = context.HttpContext.Items["CorrelationId"]?.ToString()
            });

            // Crear respuesta de error envuelta
            var wrappedResponse = new
            {
                status = false,
                code = statusCode,
                data = (object?)null,
                errMsj = errorMessage
            };

            context.Result = new JsonResult(wrappedResponse)
            {
                StatusCode = statusCode
            };

            context.ExceptionHandled = true;
        }

        private void WrapSuccessResponse(ActionExecutedContext context, ILogger<ResponseWrapper>? logger, IWinstonLogger? winstonLogger)
        {
            var originalResult = context.Result;
            object? data = null;
            int statusCode = 200;
            //string? errorMessage = null;

            switch (originalResult)
            {
                case OkObjectResult okResult:
                    data = okResult.Value;
                    statusCode = 200;
                    break;

                case CreatedResult createdResult:
                    data = createdResult.Value;
                    statusCode = 201;
                    break;

                case CreatedAtActionResult createdAtResult:
                    data = createdAtResult.Value;
                    statusCode = 201;
                    break;

                case NoContentResult:
                    data = null;
                    statusCode = 204;
                    break;

                case BadRequestObjectResult badRequestResult:
                    var wrappedBadRequest = new
                    {
                        status = false,
                        code = 400,
                        data = (object?)null,
                        errMsj = ExtractErrorMessage(badRequestResult.Value) ?? "Solicitud incorrecta"
                    };
                    
                    context.Result = new JsonResult(wrappedBadRequest) { StatusCode = 400 };
                    return;

                case UnauthorizedResult:
                    var wrappedUnauthorized = new
                    {
                        status = false,
                        code = 401,
                        data = (object?)null,
                        errMsj = "No autorizado"
                    };
                    
                    context.Result = new JsonResult(wrappedUnauthorized) { StatusCode = 401 };
                    return;

                case UnauthorizedObjectResult unauthorizedObjectResult:
                    var wrappedUnauthorizedObj = new
                    {
                        status = false,
                        code = 401,
                        data = (object?)null,
                        errMsj = ExtractErrorMessage(unauthorizedObjectResult.Value) ?? "No autorizado"
                    };
                    
                    context.Result = new JsonResult(wrappedUnauthorizedObj) { StatusCode = 401 };
                    return;

                case ForbidResult:
                    var wrappedForbidden = new
                    {
                        status = false,
                        code = 403,
                        data = (object?)null,
                        errMsj = "Acceso prohibido"
                    };
                    
                    context.Result = new JsonResult(wrappedForbidden) { StatusCode = 403 };
                    return;

                case NotFoundResult:
                    var wrappedNotFound = new
                    {
                        status = false,
                        code = 404,
                        data = (object?)null,
                        errMsj = "Recurso no encontrado"
                    };
                    
                    context.Result = new JsonResult(wrappedNotFound) { StatusCode = 404 };
                    return;

                case NotFoundObjectResult notFoundObjectResult:
                    var wrappedNotFoundObj = new
                    {
                        status = false,
                        code = 404,
                        data = (object?)null,
                        errMsj = ExtractErrorMessage(notFoundObjectResult.Value) ?? "Recurso no encontrado"
                    };
                    
                    context.Result = new JsonResult(wrappedNotFoundObj) { StatusCode = 404 };
                    return;

                case ConflictObjectResult conflictObjectResult:
                    var wrappedConflict = new
                    {
                        status = false,
                        code = 409,
                        data = (object?)null,
                        errMsj = ExtractErrorMessage(conflictObjectResult.Value) ?? "Conflicto"
                    };
                    
                    context.Result = new JsonResult(wrappedConflict) { StatusCode = 409 };
                    return;

                case UnprocessableEntityObjectResult unprocessableEntityResult:
                    var wrappedUnprocessable = new
                    {
                        status = false,
                        code = 422,
                        data = (object?)null,
                        errMsj = ExtractErrorMessage(unprocessableEntityResult.Value) ?? "Entidad no procesable"
                    };
                    
                    context.Result = new JsonResult(wrappedUnprocessable) { StatusCode = 422 };
                    return;

                case ObjectResult objectResult:
                    data = objectResult.Value;
                    statusCode = objectResult.StatusCode ?? 200;
                    break;

                case JsonResult jsonResult:
                    data = jsonResult.Value;
                    statusCode = jsonResult.StatusCode ?? 200;
                    break;

                default:
                    // Para otros tipos de resultado con StatusCode
                    var type = originalResult?.GetType();
                    var statusProperty = type?.GetProperty("StatusCode");
                    if (statusProperty != null)
                    {
                        statusCode = (int?)statusProperty.GetValue(originalResult) ?? 200;
                    }
                    break;
            }

            // Log exitoso con Winston
            winstonLogger?.Debug("Response wrapped successfully", new
            {
                StatusCode = statusCode,
                Path = context.HttpContext.Request.Path,
                Method = context.HttpContext.Request.Method,
                UserId = context.HttpContext.User?.FindFirst("sub")?.Value ?? "Anonymous",
                CorrelationId = context.HttpContext.Items["CorrelationId"]?.ToString(),
                HasData = data != null
            });

            // Crear respuesta exitosa envuelta
            var wrappedSuccessResponse = new
            {
                status = IsSuccessStatusCode(statusCode),
                code = statusCode,
                data = data,
                errMsj = IsSuccessStatusCode(statusCode) ? (string?)null : GetErrorMessageForStatusCode(statusCode)
            };

            context.Result = new JsonResult(wrappedSuccessResponse)
            {
                StatusCode = statusCode
            };
        }

        /// <summary>
        /// Extrae el mensaje de error de diferentes tipos de objetos de respuesta
        /// </summary>
        private static string? ExtractErrorMessage(object? value)
        {
            if (value == null) return null;

            switch (value)
            {
                case string str:
                    return str;
                
                case SerializableError errors:
                    var errorMessages = new List<string>();
                    foreach (var kvp in errors)
                    {
                        if (kvp.Value is IEnumerable<object> enumerable)
                        {
                            foreach (var item in enumerable)
                            {
                                if (item?.ToString() is string errorText && !string.IsNullOrEmpty(errorText))
                                {
                                    errorMessages.Add(errorText);
                                }
                            }
                        }
                        else if (kvp.Value?.ToString() is string errorText && !string.IsNullOrEmpty(errorText))
                        {
                            errorMessages.Add(errorText);
                        }
                    }
                    return string.Join(", ", errorMessages);
                
                default:
                    return GetMessageFromObject(value);
            }
        }

        private static string? GetMessageFromObject(object obj)
        {
            var type = obj.GetType();
            
            // Buscar propiedad 'message', 'Message' o 'errMsj'
            var messageProperty = type.GetProperty("message") ?? 
                                 type.GetProperty("Message") ?? 
                                 type.GetProperty("errMsj");
            
            if (messageProperty != null && messageProperty.PropertyType == typeof(string))
            {
                return messageProperty.GetValue(obj) as string;
            }
            
            return obj.ToString();
        }

        private static int GetStatusCodeFromException(Exception exception)
        {
            return exception switch
            {
                ArgumentException or ArgumentNullException or ArgumentOutOfRangeException => 400,
                UnauthorizedAccessException => 401,
                DirectoryNotFoundException or FileNotFoundException => 404,
                InvalidOperationException => 409,
                NotImplementedException => 501,
                TimeoutException => 408,
                _ => 500
            };
        }

        private static string GetErrorMessage(Exception exception)
        {
            // En desarrollo, mostrar más detalles. En producción, mensajes genéricos.
            var isDevelopment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")?.ToLower() == "development";
            
            if (isDevelopment)
            {
                return exception.Message;
            }

            return exception switch
            {
                ArgumentException or ArgumentNullException or ArgumentOutOfRangeException => "Parámetros de solicitud inválidos",
                UnauthorizedAccessException => "No autorizado para realizar esta acción",
                DirectoryNotFoundException or FileNotFoundException => "Recurso no encontrado",
                InvalidOperationException => "Operación no válida en el estado actual",
                NotImplementedException => "Funcionalidad no implementada",
                TimeoutException => "La operación excedió el tiempo límite",
                _ => "Ocurrió un error interno del servidor"
            };
        }

        private static bool IsSuccessStatusCode(int statusCode)
        {
            return statusCode >= 200 && statusCode < 300;
        }

        private static string? GetErrorMessageForStatusCode(int statusCode)
        {
            return statusCode switch
            {
                400 => "Solicitud incorrecta",
                401 => "No autorizado",
                403 => "Acceso prohibido",
                404 => "Recurso no encontrado",
                405 => "Método no permitido",
                409 => "Conflicto",
                422 => "Entidad no procesable",
                429 => "Demasiadas solicitudes",
                500 => "Error interno del servidor",
                501 => "No implementado",
                502 => "Gateway incorrecto",
                503 => "Servicio no disponible",
                _ when statusCode >= 400 && statusCode < 500 => "Error del cliente",
                _ when statusCode >= 500 => "Error del servidor",
                _ => null
            };
        }
    }

    /// <summary>
    /// Modelo para respuestas estándar (opcional, para uso manual)
    /// </summary>
    public class StandardResponse<T>
    {
        public bool Status { get; set; }
        public int Code { get; set; }
        public T? Data { get; set; }
        public string? ErrMsj { get; set; }

        public static StandardResponse<T> Success(T data, int code = 200)
        {
            return new StandardResponse<T>
            {
                Status = true,
                Code = code,
                Data = data,
                ErrMsj = null
            };
        }

        public static StandardResponse<T> Error(string message, int code = 500)
        {
            return new StandardResponse<T>
            {
                Status = false,
                Code = code,
                Data = default(T),
                ErrMsj = message
            };
        }
    }
}
