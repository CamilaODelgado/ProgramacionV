using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using ProgramacionV.Models;

namespace ProgramacionV.Controllers
{
    public class ActividadController : Controller
    {
        private readonly IConfiguration _configuration;

        public ActividadController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        private string GetConnectionString() =>
            _configuration.GetConnectionString("MiBaseLocal")!;

        // GET: Actividad
        public IActionResult Index()
        {
            var lista = new List<ActividadViewModel>();

            using (var conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                string query = @"
                    SELECT a.Id,
                           a.Nombre,
                           ISNULL(a.Descripcion,''),
                           ISNULL(a.Horario,'')
                    FROM Actividades a
                    ORDER BY a.Nombre";

                using (var cmd = new SqlCommand(query, conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        lista.Add(new ActividadViewModel
                        {
                            Id = reader.GetInt32(0),
                            Nombre = reader.GetString(1),
                            Descripcion = reader.GetString(2),
                            Horario = reader.GetString(3)
                        });
                    }
                }
            }

            return View(lista);
        }

        // GET: Actividad/Create — SIN campo de profesor
        public IActionResult Create()
        {
            return View(new ActividadViewModel());
        }

        // POST: Actividad/Create
        [HttpPost]
        public IActionResult Create(ActividadViewModel model)
        {
            // Validar horario en rango 06:00–22:00
            string? errorHorario = ValidarRangoHorario(model.Horario);
            if (errorHorario != null)
            {
                ViewBag.Error = errorHorario;
                return View(model);
            }

            using (var conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                string query = "INSERT INTO Actividades (Nombre, Descripcion, Horario) " +
                               "VALUES (@Nombre, @Descripcion, @Horario)";
                using (var cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@Nombre", model.Nombre);
                    cmd.Parameters.AddWithValue("@Descripcion", model.Descripcion ?? "");
                    cmd.Parameters.AddWithValue("@Horario", model.Horario ?? "");
                    cmd.ExecuteNonQuery();
                }
            }

            HttpContext.Session.SetString("MensajeExito",
                $"Actividad '{model.Nombre}' creada correctamente.");
            return RedirectToAction("Index");
        }

        // GET: Actividad/Edit/5
        public IActionResult Edit(int id)
        {
            ActividadViewModel? model = null;

            using (var conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                using (var cmd = new SqlCommand(
                    "SELECT Id, Nombre, Descripcion, Horario " +
                    "FROM Actividades WHERE Id = @Id", conn))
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
                                Descripcion = reader.IsDBNull(2) ? "" : reader.GetString(2),
                                Horario = reader.IsDBNull(3) ? "" : reader.GetString(3)
                            };
                        }
                    }
                }
            }

            if (model == null) return NotFound();
            return View(model);
        }

        // POST: Actividad/Edit/5
        [HttpPost]
        public IActionResult Edit(ActividadViewModel model)
        {
            // Validar horario en rango 06:00–22:00
            string? errorHorario = ValidarRangoHorario(model.Horario);
            if (errorHorario != null)
            {
                ViewBag.Error = errorHorario;
                return View(model);
            }

            using (var conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                using (var cmd = new SqlCommand(
                    "UPDATE Actividades SET Nombre=@Nombre, " +
                    "Descripcion=@Descripcion, Horario=@Horario WHERE Id=@Id", conn))
                {
                    cmd.Parameters.AddWithValue("@Nombre", model.Nombre);
                    cmd.Parameters.AddWithValue("@Descripcion", model.Descripcion ?? "");
                    cmd.Parameters.AddWithValue("@Horario", model.Horario ?? "");
                    cmd.Parameters.AddWithValue("@Id", model.Id);
                    cmd.ExecuteNonQuery();
                }
            }

            HttpContext.Session.SetString("MensajeExito", "Actividad actualizada correctamente.");
            return RedirectToAction("Index");
        }

        // POST: Actividad/Delete/5
        [HttpPost]
        public IActionResult Delete(int id)
        {
            using (var conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                using (var cmd = new SqlCommand(
                    "DELETE FROM Inscripciones WHERE ActividadId = @Id; " +
                    "DELETE FROM Actividades WHERE Id = @Id", conn))
                {
                    cmd.Parameters.AddWithValue("@Id", id);
                    cmd.ExecuteNonQuery();
                }
            }

            HttpContext.Session.SetString("MensajeExito", "Actividad eliminada correctamente.");
            return RedirectToAction("Index");
        }

        // ── Helpers ────────────────────────────────────────────────

        /// <summary>
        /// Valida que todos los horarios del string estén entre 06:00 y 22:00.
        /// Formato esperado: "Lunes 09:00 | Miércoles 18:30"
        /// </summary>
        private string? ValidarRangoHorario(string? horario)
        {
            if (string.IsNullOrWhiteSpace(horario)) return null;

            foreach (var segmento in horario.Split('|'))
            {
                var partes = segmento.Trim().Split(' ');
                foreach (var parte in partes)
                {
                    if (parte.Contains(':') && TimeSpan.TryParse(parte, out TimeSpan ts))
                    {
                        var apertura = new TimeSpan(6, 0, 0);
                        var cierre = new TimeSpan(22, 0, 0);
                        if (ts < apertura || ts > cierre)
                        {
                            return $"El horario '{parte}' está fuera del rango permitido " +
                                   $"(06:00 – 22:00). El gimnasio opera de lunes a viernes " +
                                   $"de 6 a 22 hs.";
                        }
                    }
                }
            }

            return null;
        }
    }
}