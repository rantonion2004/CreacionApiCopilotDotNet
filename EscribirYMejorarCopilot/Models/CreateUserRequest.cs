using System.ComponentModel.DataAnnotations;

namespace UserManagementAPI.Models;

//define las reglas de validacion para crear usuarios
// usa data annotatios para eso
// asegura que los datos sean validos antes de procesarlos
public class CreateUserRequest
{
    [Required(ErrorMessage = "El nombre es obligatorio")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "El nombre debe tener entre 2 y 50 caracteres")]
    [RegularExpression(@"^[a-zA-ZáéíóúñÑ\s]+$", ErrorMessage = "El nombre solo puede contener letras y espacios")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "El apellido es obligatorio")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "El apellido debe tener entre 2 y 50 caracteres")]
    [RegularExpression(@"^[a-zA-ZáéíóúñÑ\s]+$", ErrorMessage = "El apellido solo puede contener letras y espacios")]
    public string LastName { get; set; } = string.Empty;

    [Required(ErrorMessage = "El email es obligatorio")]
    [EmailAddress(ErrorMessage = "Email inválido")]
    public string Email { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Número de teléfono inválido")]
    [RegularExpression(@"^[0-9+\-\s]{7,15}$", ErrorMessage = "Teléfono inválido")]
    public string Phone { get; set; } = string.Empty;

    [Required(ErrorMessage = "El departamento es obligatorio")]
    [StringLength(100, ErrorMessage = "El departamento no puede tener más de 100 caracteres")]
    public string Department { get; set; } = string.Empty;
}