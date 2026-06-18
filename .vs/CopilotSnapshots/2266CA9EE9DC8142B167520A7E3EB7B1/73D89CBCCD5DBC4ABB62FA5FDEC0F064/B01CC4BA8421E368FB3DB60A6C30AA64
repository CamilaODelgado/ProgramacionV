using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using ProgramacionV.Models;

namespace ProgramacionV.Controllers
{
    public class MiembroGimnasioController : Controller
    {
        private readonly IConfiguration _configuration;

        public MiembroGimnasioController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        private string GetConnectionString() =>
            _configuration.GetConnectionString("MiBaseLocal")!;

        public IActionResult Index()
        {
            var lista = new List<MiembroGimnasioViewModel>();

            using (var conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                string query = @"SELECT m.Id, u.NombreCompleto, ISNULL(u.Dni,''), u.Email,
                                        ISNULL(u.Telefono,''), u.FechaRegistro
                         FROM MiembrosGimnasio m
                         INNER JOIN Usuarios u ON m.UsuarioId = u.Id
                         ORDER BY u.NombreCompleto";
                using (var cmd = new SqlCommand(query, conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        lista.Add(new MiembroGimnasioViewModel
                        {
                            Id = reader.GetInt32(0),
                            Nombre = reader.GetString(1),
                            Dni = reader.GetString(2),
                            Email = reader.GetString(3),
                            Telefono = reader.GetString(4),
                            FechaRegistro = reader.GetDateTime(5)
                        });
                    }
                }
            }

            return View(lista);
        }

        public IActionResult Create()
        {
            return View(new MiembroGimnasioViewModel { FechaRegistro = DateTime.Today });
        }

        [HttpPost]
        public IActionResult Create(MiembroGimnasioViewModel model)
        {
            if (DniExiste(model.Dni, null))
            {
                ViewBag.Error = $"El DNI '{model.Dni}' ya está registrado.";
                return View(model);
            }
            if (UsuarioExiste(model.Dni))
            {
                ViewBag.Error = $"El DNI '{model.Dni}' ya existe como usuario del sistema.";
                return View(model);
            }

            string passwordHash = BCrypt.Net.BCrypt.HashPassword(model.Contrasena);

            using (var conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();

                string queryMiembro = @"INSERT INTO MiembrosGimnasio
                    (Nombre, Dni, Email, Telefono, FechaRegistro, Contrasena)
                    VALUES (@Nombre, @Dni, @Email, @Telefono, @FechaRegistro, @Contrasena)";

                using (var cmd = new SqlCommand(queryMiembro, conn))
                {
                    cmd.Parameters.AddWithValue("@Nombre", model.Nombre);
                    cmd.Parameters.AddWithValue("@Dni", model.Dni);
                    cmd.Parameters.AddWithValue("@Email", model.Email ?? "");
                    cmd.Parameters.AddWithValue("@Telefono", model.Telefono ?? "");
                    cmd.Parameters.AddWithValue("@FechaRegistro", model.FechaRegistro);
                    cmd.Parameters.AddWithValue("@Contrasena", passwordHash);
                    cmd.ExecuteNonQuery();
                }

                using (var cmd = new SqlCommand(
                    "INSERT INTO Usuarios (Usuario, Contrasena) VALUES (@Usuario, @Password)",
                    conn))
                {
                    cmd.Parameters.AddWithValue("@Usuario", model.Dni);
                    cmd.Parameters.AddWithValue("@Password", passwordHash);
                    cmd.ExecuteNonQuery();
                }
            }

            HttpContext.Session.SetString("MensajeExito",
                $"Miembro '{model.Nombre}' dado de alta. Usuario de acceso: {model.Dni}");
            return RedirectToAction("Index");
        }

        public IActionResult Edit(int id)
        {
            MiembroGimnasioViewModel? model = null;

            using (var conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                string query = @"SELECT m.Id, u.NombreCompleto, u.Dni, u.Email, u.Telefono, u.FechaRegistro
                                 FROM MiembrosGimnasio m
                                 INNER JOIN usuarios u ON m.UsuarioId = u.Id
                                 WHERE m.Id = @Id";
                using (var cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@Id", id);
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            model = new MiembroGimnasioViewModel
                            {
                                Id = reader.GetInt32(0),
                                Nombre = reader.GetString(1),
                                Dni = reader.GetString(2),
                                Email = reader.GetString(3),
                                Telefono = reader.GetString(4),
                                FechaRegistro = reader.GetDateTime(5)
                            };
                        }
                    }
                }
            }

            if (model == null) return NotFound();
            return View(model);
        }

        [HttpPost]
        public IActionResult Edit(MiembroGimnasioViewModel model)
        {
            if (DniExiste(model.Dni, model.Id))
            {
                ViewBag.Error = $"El DNI '{model.Dni}' ya pertenece a otro miembro.";
                return View(model);
            }

            using (var conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();

                string dniAnterior = "";
                using (var cmd = new SqlCommand(
                    "SELECT ISNULL(u.Dni,'') FROM MiembrosGimnasio mg INNER JOIN Usuarios u ON mg.UsuarioId = u.Id WHERE mg.Id=@Id", conn))
                {
                    cmd.Parameters.AddWithValue("@Id", model.Id);
                    dniAnterior = (string)(cmd.ExecuteScalar() ?? "");
                }

                using (var cmd = new SqlCommand(@"UPDATE Usuarios
                    SET NombreCompleto=@Nombre, Dni=@Dni, Email=@Email,
                        Telefono=@Telefono, FechaRegistro=@FechaRegistro
                    WHERE Id=(SELECT UsuarioId FROM MiembrosGimnasio WHERE Id=@Id)", conn))
                {
                    cmd.Parameters.AddWithValue("@Nombre", model.Nombre);
                    cmd.Parameters.AddWithValue("@Dni", model.Dni);
                    cmd.Parameters.AddWithValue("@Email", model.Email ?? "");
                    cmd.Parameters.AddWithValue("@Telefono", model.Telefono ?? "");
                    cmd.Parameters.AddWithValue("@FechaRegistro", model.FechaRegistro);
                    cmd.Parameters.AddWithValue("@Id", model.Id);
                    cmd.ExecuteNonQuery();
                }

                if (!string.IsNullOrEmpty(dniAnterior) && dniAnterior != model.Dni)
                {
                    using (var cmd = new SqlCommand(
                        "UPDATE Usuarios SET Usuario=@Nuevo WHERE Usuario=@Anterior", conn))
                    {
                        cmd.Parameters.AddWithValue("@Nuevo", model.Dni);
                        cmd.Parameters.AddWithValue("@Anterior", dniAnterior);
                        cmd.ExecuteNonQuery();
                    }
                }
            }

            HttpContext.Session.SetString("MensajeExito", "Miembro actualizado correctamente.");
            return RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult Delete(int id)
        {
            using (var conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();

                string dni = "";
                using (var cmd = new SqlCommand(
                    "SELECT ISNULL(u.Dni,'') FROM MiembrosGimnasio mg INNER JOIN Usuarios u ON mg.UsuarioId = u.Id WHERE mg.Id=@Id", conn))
                {
                    cmd.Parameters.AddWithValue("@Id", id);
                    dni = (string)(cmd.ExecuteScalar() ?? "");
                }

                using (var cmd = new SqlCommand("DELETE FROM Inscripciones WHERE MiembroId=@Id", conn))
                { cmd.Parameters.AddWithValue("@Id", id); cmd.ExecuteNonQuery(); }

                using (var cmd = new SqlCommand("DELETE FROM Membresias WHERE MiembroId=@Id", conn))
                { cmd.Parameters.AddWithValue("@Id", id); cmd.ExecuteNonQuery(); }

                using (var cmd = new SqlCommand("DELETE FROM MiembrosGimnasio WHERE Id=@Id", conn))
                { cmd.Parameters.AddWithValue("@Id", id); cmd.ExecuteNonQuery(); }

                if (!string.IsNullOrEmpty(dni))
                {
                    using (var cmd = new SqlCommand(
                        "DELETE FROM Usuarios WHERE Usuario=@Dni", conn))
                    { cmd.Parameters.AddWithValue("@Dni", dni); cmd.ExecuteNonQuery(); }
                }
            }

            HttpContext.Session.SetString("MensajeExito",
                "Miembro y su acceso al sistema fueron eliminados.");
            return RedirectToAction("Index");
        }

        private bool DniExiste(string dni, int? excludeId)
        {
            if (string.IsNullOrWhiteSpace(dni)) return false;
            using (var conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                string sql = "SELECT COUNT(*) FROM MiembrosGimnasio mg INNER JOIN Usuarios u ON mg.UsuarioId = u.Id WHERE u.Dni=@Dni";
                if (excludeId.HasValue) sql += " AND mg.Id<>@ExcludeId";
                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@Dni", dni);
                    if (excludeId.HasValue)
                        cmd.Parameters.AddWithValue("@ExcludeId", excludeId.Value);
                    return (int)cmd.ExecuteScalar()! > 0;
                }
            }
        }

        private bool UsuarioExiste(string usuario)
        {
            using (var conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                using (var cmd = new SqlCommand(
                    "SELECT COUNT(*) FROM Usuarios WHERE Usuario=@Usuario", conn))
                {
                    cmd.Parameters.AddWithValue("@Usuario", usuario);
                    return (int)cmd.ExecuteScalar()! > 0;
                }
            }
        }
    }
}