using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using ProgramacionV.Models;

namespace ProgramacionV.Controllers
{
    public class InscripcionController : Controller
    {
        private readonly IConfiguration _configuration;

        public InscripcionController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        private string GetConnectionString() =>
            _configuration.GetConnectionString("MiBaseLocal")!;

        public IActionResult Index()
        {
            var lista = new List<InscripcionViewModel>();

            using (var conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                string query = @"
                    SELECT i.Id, i.MiembroId, u.NombreCompleto, 
                           i.ActividadId,
                           a.Nombre, 
                           a.Horario, i.FechaInscripcion
                    FROM Inscripciones i
                    INNER JOIN MiembrosGimnasio mg ON i.MiembroId  = mg.Id
                    INNER JOIN Usuarios u ON mg.UsuarioId = u.Id
                    INNER JOIN Actividades a        ON i.ActividadId = a.Id

                    ORDER BY u.NombreCompleto, a.Nombre";

                using (var cmd = new SqlCommand(query, conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        lista.Add(new InscripcionViewModel
                        {
                            Id = reader.GetInt32(0),
                            MiembroId = reader.GetInt32(1),
                            NombreMiembro = reader.GetString(2),
                            ActividadId = reader.GetInt32(3),
                            NombreActividad = reader.GetString(4),
                            HorarioActividad = reader.GetString(5),
                            FechaInscripcion = reader.GetDateTime(6)
                        });
                    }
                }
            }

            return View(lista);
        }

        public IActionResult Create()
        {
            CargarMiembros();
            CargarActividades();
            return View(new InscripcionViewModel { FechaInscripcion = DateTime.Today });
        }

        [HttpPost]
        public IActionResult Create(InscripcionViewModel model)
        {
            string horario = ObtenerHorario(model.ActividadId);

            if (!string.IsNullOrWhiteSpace(horario))
            {
                string? errorDia = ValidarDia(model.FechaInscripcion, horario);
                if (errorDia != null)
                {
                    ViewBag.Error = errorDia;
                    CargarMiembros();
                    CargarActividades();
                    return View(model);
                }
            }

            using (var conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();

                using (var cmdCheck = new SqlCommand(
                    "SELECT COUNT(*) FROM Inscripciones " +
                    "WHERE MiembroId=@MiembroId AND ActividadId=@ActividadId", conn))
                {
                    cmdCheck.Parameters.AddWithValue("@MiembroId", model.MiembroId);
                    cmdCheck.Parameters.AddWithValue("@ActividadId", model.ActividadId);
                    if ((int)cmdCheck.ExecuteScalar()! > 0)
                    {
                        ViewBag.Error = "El miembro ya está inscripto en esta actividad.";
                        CargarMiembros();
                        CargarActividades();
                        return View(model);
                    }
                }

                string query = @"INSERT INTO Inscripciones
                    (MiembroId, ActividadId, FechaInscripcion)
                    VALUES (@MiembroId, @ActividadId, @FechaInscripcion)";

                using (var cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@MiembroId", model.MiembroId);
                    cmd.Parameters.AddWithValue("@ActividadId", model.ActividadId);
                    cmd.Parameters.AddWithValue("@FechaInscripcion", model.FechaInscripcion);
                    cmd.ExecuteNonQuery();
                }
            }

            HttpContext.Session.SetString("MensajeExito",
                "Inscripción registrada correctamente.");
            return RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult Delete(int id)
        {
            using (var conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                using (var cmd = new SqlCommand(
                    "DELETE FROM Inscripciones WHERE Id=@Id", conn))
                {
                    cmd.Parameters.AddWithValue("@Id", id);
                    cmd.ExecuteNonQuery();
                }
            }

            HttpContext.Session.SetString("MensajeExito",
                "Inscripción eliminada correctamente.");
            return RedirectToAction("Index");
        }

        private string ObtenerHorario(int actividadId)
        {
            using (var conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                using (var cmd = new SqlCommand(
                    "SELECT ISNULL(Horario,'') FROM Actividades WHERE Id=@Id", conn))
                {
                    cmd.Parameters.AddWithValue("@Id", actividadId);
                    return (string)(cmd.ExecuteScalar() ?? "");
                }
            }
        }

        private string? ValidarDia(DateTime fecha, string horario)
        {
            var mapa = new Dictionary<string, DayOfWeek>(
                StringComparer.OrdinalIgnoreCase)
            {
                { "lunes",     DayOfWeek.Monday    },
                { "martes",    DayOfWeek.Tuesday   },
                { "miércoles", DayOfWeek.Wednesday },
                { "miercoles", DayOfWeek.Wednesday },
                { "jueves",    DayOfWeek.Thursday  },
                { "viernes",   DayOfWeek.Friday    },
                { "sábado",    DayOfWeek.Saturday  },
                { "sabado",    DayOfWeek.Saturday  },
                { "domingo",   DayOfWeek.Sunday    }
            };

            var habilitados = new List<DayOfWeek>();
            var nombres = new List<string>();

            foreach (var seg in horario.Split('|'))
            {
                string dia = seg.Trim().Split(' ')[0].Trim().ToLower();
                if (mapa.TryGetValue(dia, out DayOfWeek dow))
                {
                    habilitados.Add(dow);
                    nombres.Add(char.ToUpper(dia[0]) + dia[1..]);
                }
            }

            if (habilitados.Count == 0) return null;
            if (habilitados.Contains(fecha.DayOfWeek)) return null;

            string diaFecha = fecha.DayOfWeek switch
            {
                DayOfWeek.Monday => "lunes",
                DayOfWeek.Tuesday => "martes",
                DayOfWeek.Wednesday => "miércoles",
                DayOfWeek.Thursday => "jueves",
                DayOfWeek.Friday => "viernes",
                DayOfWeek.Saturday => "sábado",
                DayOfWeek.Sunday => "domingo",
                _ => fecha.DayOfWeek.ToString()
            };

            return $"La fecha {fecha:dd/MM/yyyy} cae en {diaFecha}, " +
                   $"pero esta actividad solo se dicta los: " +
                   $"{string.Join(", ", nombres)}. Elegí una fecha válida.";
        }

        private void CargarMiembros()
        {
            var miembros = new List<MiembroGimnasioViewModel>();
            using (var conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                using (var cmd = new SqlCommand(
                    "SELECT m.Id, u.NombreCompleto, ISNULL(u.Dni,'') " +
                    "FROM MiembrosGimnasio m " +
                    "INNER JOIN Usuarios u ON m.UsuarioId = u.Id " +
                    "ORDER BY u.NombreCompleto", conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                        miembros.Add(new MiembroGimnasioViewModel
                        {
                            Id = reader.GetInt32(0),
                            Nombre = reader.GetString(1),
                            Dni = reader.GetString(2)
                        });
                }
            }
            ViewBag.Miembros = miembros;
        }

        private void CargarActividades()
        {
            var actividades = new List<ActividadViewModel>();
            using (var conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                string q = @"SELECT a.Id, a.Nombre,
                                    ISNULL(a.Horario,''), ISNULL(a.Descripcion,'')
                             FROM Actividades a
                             ORDER BY a.Nombre";
                using (var cmd = new SqlCommand(q, conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                        actividades.Add(new ActividadViewModel
                        {
                            Id = reader.GetInt32(0),
                            Nombre = reader.GetString(1),
                            Horario = reader.GetString(2),
                            Descripcion = reader.GetString(3)
                        });
                }
            }
            ViewBag.Actividades = actividades;
        }
    }
}