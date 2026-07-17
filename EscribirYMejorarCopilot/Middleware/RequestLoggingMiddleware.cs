using System.Diagnostics;
using System.Text;

namespace UserManagementAPI.Middleware;

public class RequestLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;

    public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var stopwatch = Stopwatch.StartNew();
        var request = context.Request;
        
        // ✅ 1. Registrar solicitud entrante
        var requestLog = new StringBuilder();
        requestLog.AppendLine("📥 SOLICITUD ENTRANTE");
        requestLog.AppendLine($"  Método: {request.Method}");
        requestLog.AppendLine($"  Ruta: {request.Path}");
        requestLog.AppendLine($"  Query: {request.QueryString}");
        requestLog.AppendLine($"  IP: {context.Connection.RemoteIpAddress}");
        requestLog.AppendLine($"  User-Agent: {request.Headers["User-Agent"]}");
        
        // ✅ Leer body (si existe)
        if (request.ContentLength > 0 && request.HasJsonContentType())
        {
            request.EnableBuffering();
            var body = await new StreamReader(request.Body).ReadToEndAsync();
            request.Body.Position = 0;
            requestLog.AppendLine($"  Body: {body}");
        }
        
        _logger.LogInformation(requestLog.ToString());

        // ✅ 2. Ejecutar el siguiente middleware
        await _next(context);

        // ✅ 3. Registrar respuesta saliente
        stopwatch.Stop();
        var response = context.Response;
        
        var responseLog = new StringBuilder();
        responseLog.AppendLine("📤 RESPUESTA SALIENTE");
        responseLog.AppendLine($"  Status Code: {response.StatusCode}");
        responseLog.AppendLine($"  Tiempo de respuesta: {stopwatch.ElapsedMilliseconds}ms");
        responseLog.AppendLine($"  Content-Type: {response.ContentType}");
        
        _logger.LogInformation(responseLog.ToString());
        
        // ✅ 4. Log de seguridad (solo para errores)
        if (response.StatusCode >= 400)
        {
            _logger.LogWarning("⚠️ Solicitud fallida: {Method} {Path} - {StatusCode}", 
                request.Method, request.Path, response.StatusCode);
        }
    }
}