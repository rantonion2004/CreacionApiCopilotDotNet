using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using UserManagementAPI.Data;
using UserManagementAPI.Models;

namespace UserManagementAPI.Services;

public class UserService : IUserService
{
    private readonly UserDbContext _context;
    private readonly ILogger<UserService> _logger;
    private readonly IMemoryCache _cache;

    public UserService(UserDbContext context, ILogger<UserService> logger, IMemoryCache cache)
    {
        _context = context;
        _logger = logger;
        _cache = cache;
    }

    /// <summary>
    /// Obtiene todos los usuarios activos con paginación y caché
    /// </summary>
    public async Task<PagedResult<User>> GetAllUsersAsync(int page = 1, int pageSize = 10)
    {
        var cacheKey = $"users_page_{page}_{pageSize}";
        
        // ✅ Intentar obtener de caché
        if (_cache.TryGetValue(cacheKey, out PagedResult<User>? cachedResult))
        {
            _logger.LogInformation("📦 Usuarios obtenidos desde caché (página {Page})", page);
            return cachedResult!;
        }
        
        var query = _context.Users.Where(u => u.IsActive);
        var totalCount = await query.CountAsync();
        
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .OrderBy(u => u.Id)
            .ToListAsync();
        
        var result = new PagedResult<User>
        {
            Items = items,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize
        };
        
        // ✅ Guardar en caché (1 minuto)
        _cache.Set(cacheKey, result, TimeSpan.FromMinutes(1));
        
        _logger.LogInformation("📋 Usuarios obtenidos de base de datos (página {Page})", page);
        return result;
    }

    /// <summary>
    /// Obtiene un usuario por ID con caché
    /// </summary>
    public async Task<User?> GetUserByIdAsync(int id)
    {
        if (id <= 0)
        {
            _logger.LogWarning("⚠️ Intento de búsqueda con ID inválido: {Id}", id);
            return null;
        }

        var cacheKey = $"user_{id}";
        
        // ✅ Intentar obtener de caché
        if (_cache.TryGetValue(cacheKey, out User? cachedUser))
        {
            _logger.LogInformation("📦 Usuario {Id} obtenido desde caché", id);
            return cachedUser;
        }
        
        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == id && u.IsActive);
        
        if (user is not null)
        {
            _cache.Set(cacheKey, user, TimeSpan.FromMinutes(5));
            _logger.LogInformation("✅ Usuario {Id} obtenido de base de datos", id);
        }
        else
        {
            _logger.LogWarning("⚠️ Usuario {Id} no encontrado en base de datos", id);
        }
        
        return user;
    }

    /// <summary>
    /// Crea un nuevo usuario con validación de duplicados
    /// </summary>
    public async Task<User> CreateUserAsync(CreateUserRequest request)
    {
        // ✅ Validar duplicados por email
        var existingUser = await _context.Users
            .FirstOrDefaultAsync(u => u.Email == request.Email && u.IsActive);
        
        if (existingUser is not null)
        {
            _logger.LogWarning("⚠️ Intento de crear usuario con email duplicado: {Email}", request.Email);
            throw new InvalidOperationException($"El email {request.Email} ya está registrado");
        }

        var user = new User
        {
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Email = request.Email.Trim().ToLower(),
            Phone = request.Phone?.Trim() ?? string.Empty,
            Department = request.Department.Trim(),
            CreatedAt = DateTime.UtcNow,
            IsActive = true
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();
        
        // ✅ Limpiar caché de listas de usuarios
        _cache.Remove("users_page_1_10");
        
        _logger.LogInformation("✅ Usuario creado: {Id} - {Name} ({Email})", 
            user.Id, 
            $"{user.FirstName} {user.LastName}", 
            user.Email);
        
        return user;
    }

    /// <summary>
    /// Actualiza un usuario existente
    /// </summary>
    public async Task<User?> UpdateUserAsync(int id, UpdateUserRequest request)
    {
        if (id <= 0)
        {
            _logger.LogWarning("⚠️ Intento de actualización con ID inválido: {Id}", id);
            return null;
        }

        var user = await GetUserByIdAsync(id);
        if (user is null)
        {
            _logger.LogWarning("⚠️ Intento de actualizar usuario inexistente: {Id}", id);
            return null;
        }

        // ✅ Validar email duplicado (si está cambiando)
        if (!string.IsNullOrEmpty(request.Email) && 
            request.Email.Trim().ToLower() != user.Email)
        {
            var existingUser = await _context.Users
                .FirstOrDefaultAsync(u => u.Email == request.Email.Trim().ToLower() && u.IsActive);
            
            if (existingUser is not null)
            {
                _logger.LogWarning("⚠️ Intento de actualizar con email duplicado: {Email}", request.Email);
                throw new InvalidOperationException($"El email {request.Email} ya está registrado");
            }
        }

        // ✅ Actualizar solo campos que vienen en la request
        if (!string.IsNullOrEmpty(request.FirstName))
            user.FirstName = request.FirstName.Trim();
        
        if (!string.IsNullOrEmpty(request.LastName))
            user.LastName = request.LastName.Trim();
        
        if (!string.IsNullOrEmpty(request.Email))
            user.Email = request.Email.Trim().ToLower();
        
        if (!string.IsNullOrEmpty(request.Phone))
            user.Phone = request.Phone.Trim();
        
        if (!string.IsNullOrEmpty(request.Department))
            user.Department = request.Department.Trim();

        user.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();
        
        // ✅ Limpiar caché
        _cache.Remove($"user_{id}");
        _cache.Remove("users_page_1_10");
        
        _logger.LogInformation("✅ Usuario actualizado: {Id} - {Name}", 
            user.Id, 
            $"{user.FirstName} {user.LastName}");
        
        return user;
    }

    /// <summary>
    /// Elimina un usuario (soft delete)
    /// </summary>
    public async Task<bool> DeleteUserAsync(int id)
    {
        if (id <= 0)
        {
            _logger.LogWarning("⚠️ Intento de eliminación con ID inválido: {Id}", id);
            return false;
        }

        var user = await GetUserByIdAsync(id);
        if (user is null)
        {
            _logger.LogWarning("⚠️ Intento de eliminar usuario inexistente: {Id}", id);
            return false;
        }

        // ✅ Soft delete (en lugar de eliminar físicamente)
        user.IsActive = false;
        user.UpdatedAt = DateTime.UtcNow;
        
        await _context.SaveChangesAsync();
        
        // ✅ Limpiar caché
        _cache.Remove($"user_{id}");
        _cache.Remove("users_page_1_10");
        
        _logger.LogInformation("🗑️ Usuario eliminado (soft delete): {Id} - {Name}", 
            user.Id, 
            $"{user.FirstName} {user.LastName}");
        
        return true;
    }
}