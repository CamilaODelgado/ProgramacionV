using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using ProgramacionV.Models;

namespace ProgramacionV.Controllers
{
    public class ProfesorController : Controller
    {
        private readonly IConfiguration _configuration;

        public ProfesorController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        private string GetConnectionString() =>
            _configuration.GetConnectionString("MiBaseLocal")!;

        public IActionResult Index()
        {
            var lista = new List<ProfesorViewModel>();

            using (var conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                string query = "SELECT Id, Nombre, Email, Especialidad FROM Profesores ORDER BY Nombre";
                using (var cmd = new SqlCommand(query, conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        lista.Add(new ProfesorViewModel
                        {
                            Id = reader.GetInt32(0),
                            Nombre = reader.GetString(1),
                            Email = reader.IsDBNull(2) ? "" : reader.GetString(2),
                            Especialidad = reader.IsDBNull(3) ? "" : reader.GetString(3)
                        });
                    }
                }
            }

            return View(lista);
        }

        public IActionResult Create() => View(new ProfesorViewModel());

        [HttpPost]
        public IActionResult Create(ProfesorViewModel model)
        {
            using (var conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                string query = "INSERT INTO Profesores (Nombre, Email, Especialidad) VALUES (@Nombre, @Email, @Especialidad)";
                using (var cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@Nombre", model.Nombre);
                    cmd.Parameters.AddWithValue("@Email", model.Email ?? "");
                    cmd.Parameters.AddWithValue("@Especialidad", model.Especialidad ?? "");
                    cmd.ExecuteNonQuery();
                }
            }

            HttpContext.Session.SetString("MensajeExito", $"Profesor '{model.Nombre}' dado de alta correctamente.");
            return RedirectToAction("Index");
        }

        public IActionResult Edit(int id)
        {
            ProfesorViewModel? model = null;

            using (var conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                using (var cmd = new SqlCommand(
                    "SELECT Id, Nombre, Email, Especialidad FROM Profesores WHERE Id = @Id",
                    conn))
                {
                    cmd.Parameters.AddWithValue("@Id", id);
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            model = new ProfesorViewModel
                            {
                                Id = reader.GetInt32(0),
                                Nombre = reader.GetString(1),
                                Email = reader.IsDBNull(2) ? "" : reader.GetString(2),
                                Especialidad = reader.IsDBNull(3) ? "" : reader.GetString(3)
                            };
                        }
                    }
                }
            }

            if (model == null) return NotFound();
            CargarNombresActividades();
            return View(model);
        }

        private void CargarNombresActividades()
        {
            var nombres = new List<string>();
            using (var conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                using (var cmd = new SqlCommand(
                    "SELECT DISTINCT Nombre FROM Actividades ORDER BY Nombre", conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                        nombres.Add(reader.GetString(0));
                }
            }
            ViewBag.NombresActividades = nombres;
        }

        [HttpPost]
        public IActionResult Edit(ProfesorViewModel model)
        {
            using (var conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                using (var cmd = new SqlCommand("UPDATE Profesores SET Nombre=@Nombre, Email=@Email, Especialidad=@Especialidad WHERE Id=@Id", conn))
                {
                    cmd.Parameters.AddWithValue("@Nombre", model.Nombre);
                    cmd.Parameters.AddWithValue("@Email", model.Email ?? "");
                    cmd.Parameters.AddWithValue("@Especialidad", model.Especialidad ?? "");
                    cmd.Parameters.AddWithValue("@Id", model.Id);
                    cmd.ExecuteNonQuery();
                }
            }

            HttpContext.Session.SetString("MensajeExito", "Profesor actualizado correctamente.");
            return RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult Delete(int id)
        {
            using (var conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                using (var cmd = new SqlCommand(@"
                    DELETE FROM Inscripciones WHERE ActividadId IN (SELECT Id FROM Actividades WHERE ProfesorId = @Id);
                    DELETE FROM Actividades WHERE ProfesorId = @Id;
                    DELETE FROM Profesores WHERE Id = @Id", conn))
                {
                    cmd.Parameters.AddWithValue("@Id", id);
                    cmd.ExecuteNonQuery();
                }
            }

            HttpContext.Session.SetString("MensajeExito", "Profesor eliminado correctamente.");
            return RedirectToAction("Index");
        }
    }
}