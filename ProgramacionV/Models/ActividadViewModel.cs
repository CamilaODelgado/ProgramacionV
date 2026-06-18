namespace ProgramacionV.Models
{
    public class ActividadViewModel
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public TimeSpan HorarioInicio { get; set; }
        public TimeSpan HorarioFin { get; set; }
        public int ProfesorId { get; set; }
        public string Horario { get; set; } = string.Empty;
        public string? NombreProfesor { get; set; }
        public int TotalInscritos { get; set; }
    }
}
