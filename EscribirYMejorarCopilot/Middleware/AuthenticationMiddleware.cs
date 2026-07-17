using System.IdentityModel.Tokens.Jwt;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace UserManagementAPI.Middleware;

public class AuthenticationMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<AuthenticationMiddleware> _logger;
    private readonly IConfiguration _configuration;

    public AuthenticationMiddleware(
        RequestDelegate next, 
        ILogger<AuthenticationMiddleware> logger,
        IConfiguration configuration)
    {
        _next = next;
        _logger = logger;
        _configuration = configuration;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // ✅ Excluir rutas públicas (Swagger, health, etc.)
        if (IsPublicRoute(context.Request.Path))
        {
            _logger.LogInformation("🔓 Ruta pública: {Path}", context.Request.Path);
            await _next(context);
            return;
        }

        // ✅ Obtener token del header Authorization
        var token = GetTokenFromHeader(context.Request);
        
        if (string.IsNullOrEmpty(token))
        {
            _logger.LogWarning("⚠️ Token no proporcionado para {Path}", context.Request.Path);
            context.Response.StatusCode = 401;
            await context.Response.WriteAsJsonAsync(new
            {
                error = "Token no proporcionado",
                message = "Se requiere un token de autenticación",
                statusCode = 401
            });
            return;
        }

        // ✅ Validar token
        var principal = ValidateToken(token);
        
        if (principal is null)
        {
            _logger.LogWarning("⚠️ Token inválido para {Path}", context.Request.Path);
            context.Response.StatusCode = 401;
            await context.Response.WriteAsJsonAsync(new
            {
                error = "Token inválido",
                message = "El token proporcionado no es válido o ha expirado",
                statusCode = 401
            });
            return;
        }

        // ✅ Usuario autenticado
        context.User = principal;
        _logger.LogInformation("✅ Usuario autenticado: {User}", 
            principal.Identity?.Name ?? "Usuario anónimo");

        await _next(context);
    }

    private bool IsPublicRoute(string path)
    {
        // ✅ Rutas que no requieren autenticación
        var publicPaths = new[]
        {
            "/swagger",
            "/openapi",
            "/health",
            "/ping",
            "/auth/login"
        };

        return publicPaths.Any(p => path.StartsWith(p, StringComparison.OrdinalIgnoreCase));
    }

    private string? GetTokenFromHeader(HttpRequest request)
    {
        var authHeader = request.Headers["Authorization"].ToString();
        
        if (string.IsNullOrEmpty(authHeader))
            return null;
        
        // ✅ Bearer <token>
        if (authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return authHeader.Substring("Bearer ".Length).Trim();
        }
        
        return authHeader.Trim();
    }

    private System.Security.Claims.ClaimsPrincipal? ValidateToken(string token)
    {
        try
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var key = Encoding.UTF8.GetBytes(_configuration["Jwt:Key"] ?? "MiClaveSecretaDeAlMenos32Caracteres");

            var validationParameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(key),
                ValidateIssuer = true,
                ValidIssuer = _configuration["Jwt:Issuer"] ?? "UserManagementAPI",
                ValidateAudience = true,
                ValidAudience = _configuration["Jwt:Audience"] ?? "UserManagementAPI",
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero
            };

            var principal = tokenHandler.ValidateToken(token, validationParameters, out _);
            return principal;
        }
        catch (Exception ex)
        {
            _logger.LogWarning("⚠️ Error al validar token: {Message}", ex.Message);
            return null;
        }
    }
}