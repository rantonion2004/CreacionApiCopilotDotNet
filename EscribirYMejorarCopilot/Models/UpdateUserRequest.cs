using System.ComponentModel.DataAnnotations;

namespace UserManagementAPI.Models;

public class UpdateUserRequest
{
    [StringLength(50, MinimumLength = 2, ErrorMessage = "El nombre debe tener entre 2 y 50 caracteres")]
    [RegularExpression(@"^[a-zA-ZáéíóúñÑ\s]+$", ErrorMessage = "El nombre solo puede contener letras y espacios")]
    public string? FirstName { get; set; }

    [StringLength(50, MinimumLength = 2, ErrorMessage = "El apellido debe tener entre 2 y 50 caracteres")]
    [RegularExpression(@"^[a-zA-ZáéíóúñÑ\s]+$", ErrorMessage = "El apellido solo puede contener letras y espacios")]
    public string? LastName { get; set; }

    [EmailAddress(ErrorMessage = "Email inválido")]
    public string? Email { get; set; }

    [Phone(ErrorMessage = "Número de teléfono inválido")]
    [RegularExpression(@"^[0-9+\-\s]{7,15}$", ErrorMessage = "Teléfono inválido")]
    public string? Phone { get; set; }

    [StringLength(100, ErrorMessage = "El departamento no puede tener más de 100 caracteres")]
    public string? Department { get; set; }
}