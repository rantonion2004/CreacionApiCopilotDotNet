using System.Text.Json;

namespace UserManagementAPI.Middleware;

//captura cualquier excepcion no controlada, hace un trycatch al rededor del next context
//para devolver respuestas json consistentes
public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
            
            // ✅ Capturar errores de autenticación (401/403)
            if (context.Response.StatusCode == 401)
            {
                await HandleUnauthorizedResponse(context);
            }
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        _logger.LogError(exception, "❌ Excepción no controlada en {Path}", context.Request.Path);

        context.Response.StatusCode = 500;
        context.Response.ContentType = "application/json";

        var response = new
        {
            error = "Ocurrió un error interno en el servidor",
            traceId = context.TraceIdentifier,
            statusCode = 500,
            timestamp = DateTime.UtcNow
        };

        var json = JsonSerializer.Serialize(response);
        await context.Response.WriteAsync(json);
    }

    private async Task HandleUnauthorizedResponse(HttpContext context)
    {
        if (!context.Response.HasStarted)
        {
            context.Response.ContentType = "application/json";
            var response = new
            {
                error = "No autorizado",
                message = "Token inválido o ausente",
                statusCode = 401,
                timestamp = DateTime.UtcNow
            };
            var json = JsonSerializer.Serialize(response);
            await context.Response.WriteAsync(json);
        }
    }
}