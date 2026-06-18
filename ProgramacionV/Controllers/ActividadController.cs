using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using ProgramacionV.Models;

namespace ProgramacionV.Controllers
{
    public class ActividadController : Controller
    {
        private readonly IConfiguration _configuration;
        private const int MAX_ACTIVIDADES_POR_PROFESOR = 5;

        public ActividadController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        private string GetConnectionString() =>
            _configuration.GetConnectionString("MiBaseLocal")!;

        public IActionResult Index()
        {
            var lista = new List<ActividadViewModel>();

            using (var conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                string query = @"SELECT a.Id, a.Nombre, a.Descripcion, a.HorarioInicio, 
                                       a.HorarioFin, a.ProfesorId, a.Horario, u.NombreCompleto,
                                       COUNT(i.Id) as TotalInscritos
                                FROM Actividades a
                                LEFT JOIN Profesores p ON a.ProfesorId = p.Id
                                LEFT JOIN Usuarios u ON p.usuarioId = u.Id
                                LEFT JOIN Inscripciones i ON a.Id = i.ActividadId
                                GROUP BY a.Id, a.Nombre, a.Descripcion, a.HorarioInicio, 
                                         a.HorarioFin, a.ProfesorId, a.Horario, u.NombreCompleto
                                ORDER BY a.Nombre";

                using (var cmd = new SqlCommand(query, conn))
                {
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                         {
                             lista.Add(new ActividadViewModel
                             {
                                 Id = reader.IsDBNull(0) ? 0 : reader.GetInt32(0),
                                 Nombre = reader.IsDBNull(1) ? string.Empty : reader.GetString(1),
                                 Descripcion = reader.IsDBNull(2) ? string.Empty : reader.GetString(2),
                                 HorarioInicio = reader.IsDBNull(3) ? TimeSpan.Zero : reader.GetTimeSpan(3),
                                 HorarioFin = reader.IsDBNull(4) ? TimeSpan.Zero : reader.GetTimeSpan(4),
                                 ProfesorId = reader.IsDBNull(5) ? 0 : reader.GetInt32(5),
                                 Horario = reader.IsDBNull(6) ? string.Empty : reader.GetString(6),
                                 NombreProfesor = reader.IsDBNull(7) ? "Sin asignar" : reader.GetString(7),
                                 TotalInscritos = reader.IsDBNull(8) ? 0 : reader.GetInt32(8)
                             });
                         }
                    }
                }
            }

            return View(lista);
        }

        public IActionResult Create()
        {
            CargarProfesores();
            return View(new ActividadViewModel());
        }

        [HttpPost]
        public IActionResult Create(ActividadViewModel model)
        {
            if (string.IsNullOrWhiteSpace(model.Nombre))
            {
                ViewBag.Error = "El nombre de la actividad es requerido.";
                CargarProfesores();
                return View(model);
            }

            if (model.ProfesorId <= 0)
            {
                ViewBag.Error = "Debe seleccionar un profesor.";
                CargarProfesores();
                return View(model);
            }

            // Validar que HorarioFin > HorarioInicio
            if (model.HorarioFin <= model.HorarioInicio)
            {
                ViewBag.Error = "La hora de fin debe ser posterior a la hora de inicio.";
                CargarProfesores();
                return View(model);
            }

            // Validar máximo de actividades por profesor
            int actividadesProfesor = ObtenerCountActividadesProfesor(model.ProfesorId);
            if (actividadesProfesor >= MAX_ACTIVIDADES_POR_PROFESOR)
            {
                ViewBag.Error = $"El profesor ya tiene {MAX_ACTIVIDADES_POR_PROFESOR} actividades asignadas. No puede asignar más.";
                CargarProfesores();
                return View(model);
            }

            // Validar que no haya conflicto de horarios
            if (HayConflictoHorario(model.ProfesorId, model.HorarioInicio, model.HorarioFin, model.Horario, null))
            {
                ViewBag.Error = "El profesor ya tiene una actividad en ese horario. Selecciona otro horario.";
                CargarProfesores();
                return View(model);
            }

            using (var conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                using (var cmd = new SqlCommand(@"
                    INSERT INTO Actividades 
                    (Nombre, Descripcion, HorarioInicio, HorarioFin, ProfesorId, Horario)
                    VALUES (@Nombre, @Descripcion, @HorarioInicio, @HorarioFin, @ProfesorId, @Horario)", 
                    conn))
                {
                    cmd.Parameters.AddWithValue("@Nombre", model.Nombre);
                    cmd.Parameters.AddWithValue("@Descripcion", model.Descripcion ?? "");
                    cmd.Parameters.AddWithValue("@HorarioInicio", model.HorarioInicio);
                    cmd.Parameters.AddWithValue("@HorarioFin", model.HorarioFin);
                    cmd.Parameters.AddWithValue("@ProfesorId", model.ProfesorId);
                    cmd.Parameters.AddWithValue("@Horario", model.Horario ?? "");
                    cmd.ExecuteNonQuery();
                }
            }

            HttpContext.Session.SetString("MensajeExito", $"Actividad '{model.Nombre}' creada correctamente.");
            return RedirectToAction("Index");
        }

        public IActionResult Edit(int id)
        {
            ActividadViewModel? model = null;

            using (var conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                using (var cmd = new SqlCommand(@"
                    SELECT Id, Nombre, Descripcion, HorarioInicio, HorarioFin, ProfesorId, Horario
                    FROM Actividades
                    WHERE Id = @Id", 
                    conn))
                {
                    cmd.Parameters.AddWithValue("@Id", id);
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            model = new ActividadViewModel
                            {
                                Id = reader.GetInt32(0),
                                Nombre = reader.GetString(1),
                                Descripcion = reader.GetString(2),
                                HorarioInicio = reader.GetTimeSpan(3),
                                HorarioFin = reader.GetTimeSpan(4),
                                ProfesorId = reader.GetInt32(5),
                                Horario = reader.GetString(6)
                            };
                        }
                    }
                }
            }

            if (model == null) return NotFound();

            CargarProfesores();
            return View(model);
        }

        [HttpPost]
        public IActionResult Edit(ActividadViewModel model)
        {
            if (string.IsNullOrWhiteSpace(model.Nombre))
            {
                ViewBag.Error = "El nombre de la actividad es requerido.";
                CargarProfesores();
                return View(model);
            }

            if (model.ProfesorId <= 0)
            {
                ViewBag.Error = "Debe seleccionar un profesor.";
                CargarProfesores();
                return View(model);
            }

            // Validar que HorarioFin > HorarioInicio
            if (model.HorarioFin <= model.HorarioInicio)
            {
                ViewBag.Error = "La hora de fin debe ser posterior a la hora de inicio.";
                CargarProfesores();
                return View(model);
            }

            // Validar que no haya conflicto de horarios (excluyendo la actividad actual)
            if (HayConflictoHorario(model.ProfesorId, model.HorarioInicio, model.HorarioFin, model.Horario, model.Id))
            {
                ViewBag.Error = "El profesor ya tiene una actividad en ese horario. Selecciona otro horario.";
                CargarProfesores();
                return View(model);
            }

            using (var conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                using (var cmd = new SqlCommand(@"
                    UPDATE Actividades 
                    SET Nombre = @Nombre, Descripcion = @Descripcion, 
                        HorarioInicio = @HorarioInicio, HorarioFin = @HorarioFin, 
                        ProfesorId = @ProfesorId, Horario = @Horario
                    WHERE Id = @Id", 
                    conn))
                {
                    cmd.Parameters.AddWithValue("@Nombre", model.Nombre);
                    cmd.Parameters.AddWithValue("@Descripcion", model.Descripcion ?? "");
                    cmd.Parameters.AddWithValue("@HorarioInicio", model.HorarioInicio);
                    cmd.Parameters.AddWithValue("@HorarioFin", model.HorarioFin);
                    cmd.Parameters.AddWithValue("@ProfesorId", model.ProfesorId);
                    cmd.Parameters.AddWithValue("@Horario", model.Horario ?? "");
                    cmd.Parameters.AddWithValue("@Id", model.Id);
                    cmd.ExecuteNonQuery();
                }
            }

            HttpContext.Session.SetString("MensajeExito", $"Actividad '{model.Nombre}' actualizada correctamente.");
            return RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult Delete(int id)
        {
            using (var conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                using (var cmd = new SqlCommand(@"
                    DELETE FROM Inscripciones WHERE ActividadId = @Id;
                    DELETE FROM Actividades WHERE Id = @Id", 
                    conn))
                {
                    cmd.Parameters.AddWithValue("@Id", id);
                    cmd.ExecuteNonQuery();
                }
            }

            HttpContext.Session.SetString("MensajeExito", "Actividad eliminada correctamente.");
            return RedirectToAction("Index");
        }

        private void CargarProfesores()
        {
            var profesores = new List<ProfesorViewModel>();

            using (var conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                using (var cmd = new SqlCommand(@"
                    SELECT p.Id, u.NombreCompleto
                    FROM Profesores p
                    INNER JOIN Usuarios u ON p.usuarioId = u.Id
                    ORDER BY u.NombreCompleto", 
                    conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        profesores.Add(new ProfesorViewModel
                        {
                            Id = reader.GetInt32(0),
                            Nombre = reader.GetString(1)
                        });
                    }
                }
            }

            ViewBag.Profesores = profesores;
        }

        private void CargarProfesoresFiltro()
        {
            var profesores = new List<ProfesorViewModel>();

            using (var conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                using (var cmd = new SqlCommand(@"
                    SELECT p.Id, u.NombreCompleto
                    FROM Profesores p
                    INNER JOIN Usuarios u ON p.usuarioId = u.Id
                    ORDER BY u.NombreCompleto", 
                    conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        profesores.Add(new ProfesorViewModel
                        {
                            Id = reader.GetInt32(0),
                            Nombre = reader.GetString(1)
                        });
                    }
                }
            }

            ViewBag.ProfesoresFiltro = profesores;
        }

        private int ObtenerCountActividadesProfesor(int profesorId)
        {
            using (var conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                using (var cmd = new SqlCommand(
                    "SELECT COUNT(*) FROM Actividades WHERE ProfesorId = @ProfesorId", conn))
                {
                    cmd.Parameters.AddWithValue("@ProfesorId", profesorId);
                    return (int)cmd.ExecuteScalar()!;
                }
            }
        }

        private bool HayConflictoHorario(int profesorId, TimeSpan inicio, TimeSpan fin, string horario, int? actividadActualId)
        {
            using (var conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                string query = @"SELECT COUNT(*) FROM Actividades 
                               WHERE ProfesorId = @ProfesorId 
                               AND Horario = @Horario
                               AND (
                                   (HorarioInicio < @HorarioFin AND HorarioFin > @HorarioInicio)
                               )";

                // Si se está editando, excluir la actividad actual
                if (actividadActualId.HasValue)
                    query += " AND Id != @ActividadId";

                using (var cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@ProfesorId", profesorId);
                    cmd.Parameters.AddWithValue("@HorarioInicio", inicio);
                    cmd.Parameters.AddWithValue("@HorarioFin", fin);
                    cmd.Parameters.AddWithValue("@Horario", horario ?? "");

                    if (actividadActualId.HasValue)
                        cmd.Parameters.AddWithValue("@ActividadId", actividadActualId.Value);

                    return (int)cmd.ExecuteScalar()! > 0;
                }
            }
        }
    }
}