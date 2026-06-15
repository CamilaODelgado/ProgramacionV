namespace ProgramacionV.Models
{
    public class MembresiaViewModel
    {
        public int Id { get; set; }
        public int MiembroId { get; set; }
        public string NombreMiembro { get; set; } = string.Empty;
        public string Tipo { get; set; } = string.Empty;
        public string Estado { get; set; } = "Activa";
        public DateTime FechaVencimiento { get; set; }
    }
}