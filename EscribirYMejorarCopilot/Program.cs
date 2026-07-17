using Microsoft.EntityFrameworkCore;
using Serilog;
using UserManagementAPI.Data;
using UserManagementAPI.Services;
using UserManagementAPI.Middleware;

var builder = WebApplication.CreateBuilder(args);

// Configurar Serilog, hacer que imprima ala consola y los logs en una api
Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .WriteTo.File("logs/userapi-.txt", rollingInterval: RollingInterval.Day)
    .Enrich.FromLogContext()
    .CreateLogger();

//Reemplaza el sistema de logging de .Net a serilog
builder.Host.UseSerilog();

// Agregar servicios, los controllers, open api, cache y el DbContext
builder.Services.AddControllers();
//habilita la generacion de documentacion de OpenApi(Swagger)
builder.Services.AddOpenApi();
//registra el servicio de cache de memoria para almacenar datos en memoria y mejorar el rendimiento
builder.Services.AddMemoryCache();
//registra el contexto de la base de datos, configura un EF Core para usar una base de datos
// en memoria, simula una base de datos real sin dependencias externas
builder.Services.AddDbContext<UserDbContext>(options =>
    options.UseInMemoryDatabase("UserDb"));
//registra el servicio de usuarios con ciclo de vida Scoped
builder.Services.AddScoped<IUserService, UserService>();

//Configurar CORS(Cross-Origin Resource Sharing), permite cualquier origen, metodo y header
// para permitir que front ends consuman la api
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

//Agregar autenticación (para Swagger)
builder.Services.AddAuthentication();
builder.Services.AddAuthorization();

var app = builder.Build();

// Configurar OpenAPI
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "User Management API V1");
        options.RoutePrefix = "swagger";
    });
}

// ════════════════════════════════════════════════════════════
// ✅ ORDEN DE MIDDLEWARE (CORRECTO)
// ════════════════════════════════════════════════════════════

// 1️⃣ GLOBAL EXCEPTION HANDLER (Primero - captura todo)
app.UseMiddleware<GlobalExceptionMiddleware>();

// 2️⃣ HTTPS REDIRECTION
app.UseHttpsRedirection();

// 3️⃣ CORS
app.UseCors("AllowAll");

// 4️⃣ AUTHENTICATION (Antes de Authorization)
app.UseMiddleware<AuthenticationMiddleware>();  // ← ¡NUEVO!
app.UseAuthorization();

// 5️⃣ REQUEST LOGGING (Después de auth, para registrar usuarios autenticados)
app.UseMiddleware<RequestLoggingMiddleware>();  // ← ¡MEJORADO!

// 6️⃣ ENDPOINTS
app.MapControllers();

// ✅ Seed de datos
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<UserDbContext>();
    dbContext.Database.EnsureCreated();
}

app.Run();