using UserManagementAPI.Models;

namespace UserManagementAPI.Services;

public interface IUserService
{
    /// <summary>
    /// Obtiene todos los usuarios activos con paginación
    /// </summary>
    Task<PagedResult<User>> GetAllUsersAsync(int page = 1, int pageSize = 10);
    
    /// <summary>
    /// Obtiene un usuario por ID
    /// </summary>
    Task<User?> GetUserByIdAsync(int id);
    
    /// <summary>
    /// Crea un nuevo usuario
    /// </summary>
    Task<User> CreateUserAsync(CreateUserRequest request);
    
    /// <summary>
    /// Actualiza un usuario existente
    /// </summary>
    Task<User?> UpdateUserAsync(int id, UpdateUserRequest request);
    
    /// <summary>
    /// Elimina un usuario (soft delete)
    /// </summary>
    Task<bool> DeleteUserAsync(int id);
}