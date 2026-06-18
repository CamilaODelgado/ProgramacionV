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
                string query = @"SELECT p.Id, u.NombreCompleto, u.Email
                                FROM Profesores p
                                INNER JOIN Usuarios u ON p.usuarioId = u.Id
                                ORDER BY u.NombreCompleto";
                using (var cmd = new SqlCommand(query, conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        lista.Add(new ProfesorViewModel
                        {
                            Id = reader.GetInt32(0),
                            Nombre = reader.GetString(1),
                            Email = reader.IsDBNull(2) ? "" : reader.GetString(2)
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
                // Primero crear el usuario
                string queryUsuario = @"INSERT INTO Usuarios (NombreCompleto, Email, Usuario, Contrasena, Rol, Telefono, Dni, FechaRegistro)
                                        VALUES (@Nombre, @Email, @Nombre, '', 'Profesor', '', '', GETDATE());
                                        SELECT SCOPE_IDENTITY();";
                int usuarioId = 0;
                using (var cmd = new SqlCommand(queryUsuario, conn))
                {
                    cmd.Parameters.AddWithValue("@Nombre", model.Nombre);
                    cmd.Parameters.AddWithValue("@Email", model.Email ?? "");
                    usuarioId = Convert.ToInt32(cmd.ExecuteScalar());
                }

                // Luego crear el profesor vinculado al usuario
                string queryProfesor = "INSERT INTO Profesores (usuarioId) VALUES (@usuarioId)";
                using (var cmd = new SqlCommand(queryProfesor, conn))
                {
                    cmd.Parameters.AddWithValue("@usuarioId", usuarioId);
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
                    @"SELECT p.Id, u.NombreCompleto, u.Email
                      FROM Profesores p
                      INNER JOIN Usuarios u ON p.usuarioId = u.Id
                      WHERE p.Id = @Id",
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
                                Email = reader.IsDBNull(2) ? "" : reader.GetString(2)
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
                // Obtener el usuarioId del profesor
                int usuarioId = 0;
                using (var cmd = new SqlCommand("SELECT usuarioId FROM Profesores WHERE Id = @Id", conn))
                {
                    cmd.Parameters.AddWithValue("@Id", model.Id);
                    var result = cmd.ExecuteScalar();
                    if (result != null)
                        usuarioId = Convert.ToInt32(result);
                }

                // Actualizar el usuario
                if (usuarioId > 0)
                {
                    using (var cmd = new SqlCommand("UPDATE Usuarios SET NombreCompleto=@Nombre, Email=@Email WHERE Id=@UsuarioId", conn))
                    {
                        cmd.Parameters.AddWithValue("@Nombre", model.Nombre);
                        cmd.Parameters.AddWithValue("@Email", model.Email ?? "");
                        cmd.Parameters.AddWithValue("@UsuarioId", usuarioId);
                        cmd.ExecuteNonQuery();
                    }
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