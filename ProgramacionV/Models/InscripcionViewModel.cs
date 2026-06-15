namespace ProgramacionV.Models
{
    public class InscripcionViewModel
    {
        public int Id { get; set; }
        public int MiembroId { get; set; }
        public string NombreMiembro { get; set; } = string.Empty;
        public int ActividadId { get; set; }
        public string NombreActividad { get; set; } = string.Empty;
        public string HorarioActividad { get; set; } = string.Empty;
        public DateTime FechaInscripcion { get; set; }
    }
}