using System.ComponentModel.DataAnnotations;

namespace ProgramacionV.Models
{
    public class UsuarioViewModel
    {
        public int Id { get; set; }
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string ConfirmPassword { get; set; } = string.Empty;
        public string NombreCompleto { get; set; } = string.Empty;
        public string Dni { get; set; } = string.Empty;

        [EmailAddress(ErrorMessage = "Por favor ingrese un correo electrónico válido.")]
        public string Email { get; set; } = string.Empty;

        public string Telefono { get; set; } = string.Empty;
        public string Rol { get; set; } = "Miembro";
        public DateTime FechaRegistro { get; set; }
    }
}