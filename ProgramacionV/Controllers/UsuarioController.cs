using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using ProgramacionV.Models;

namespace ProgramacionV.Controllers
{
    public class UsuarioController : Controller
    {
        private readonly IConfiguration _configuration;

        public UsuarioController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        private string GetConnectionString() =>
            _configuration.GetConnectionString("MiBaseLocal")!;

        // ── LOGIN ─────────────────────────────────────────────────

        public ActionResult Index()
        {
            return View();
        }

        [HttpPost]
        public IActionResult Index(UsuarioViewModel model)
        {
            using (var conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                using (var cmd = new SqlCommand(
                    "SELECT Contrasena FROM Usuarios WHERE Usuario = @Usuario", conn))
                {
                    cmd.Parameters.AddWithValue("@Usuario", model.Username);
                    object resultado = cmd.ExecuteScalar();

                    if (resultado != null &&
                        BCrypt.Net.BCrypt.Verify(model.Password, resultado.ToString()!))
                    {
                        HttpContext.Session.SetString("UsuarioLogueado", model.Username);
                        return RedirectToAction("Index", "Home");
                    }
                }
            }

            ViewBag.Error = "Usuario o contraseña incorrectos.";
            return View(model);
        }

        // ── LOGOUT ────────────────────────────────────────────────

        public ActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Index");
        }

        // ── LISTA DE USUARIOS ─────────────────────────────────────

        public IActionResult Lista()
        {
            var logueado = HttpContext.Session.GetString("UsuarioLogueado");
            if (logueado == null) return RedirectToAction("Index");

            var lista = new List<UsuarioViewModel>();

            using (var conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                string query = @"SELECT Id, Usuario, ISNULL(NombreCompleto,''),
                                        ISNULL(Dni,''), ISNULL(Email,''),
                                        ISNULL(Telefono,''), ISNULL(Rol,'Miembro'),
                                        ISNULL(CAST(FechaRegistro AS NVARCHAR),'')
                                 FROM Usuarios ORDER BY NombreCompleto, Usuario";

                using (var cmd = new SqlCommand(query, conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        lista.Add(new UsuarioViewModel
                        {
                            Id = reader.GetInt32(0),
                            Username = reader.GetString(1),
                            NombreCompleto = reader.GetString(2),
                            Dni = reader.GetString(3),
                            Email = reader.GetString(4),
                            Telefono = reader.GetString(5),
                            Rol = reader.GetString(6),
                            FechaRegistro = reader.GetString(7) != ""
                                             ? DateTime.Parse(reader.GetString(7))
                                             : DateTime.Today
                        });
                    }
                }
            }

            return View(lista);
        }

        // ── ALTA DE USUARIO ───────────────────────────────────────

        public ActionResult Create()
        {
            var usuario = HttpContext.Session.GetString("UsuarioLogueado");
            if (usuario == null) return RedirectToAction("Index");

            return View(new UsuarioViewModel { FechaRegistro = DateTime.Today });
        }

        [HttpPost]
        public IActionResult Create(UsuarioViewModel model)
        {
            // Validar contraseñas coincidan
            if (model.Password != model.ConfirmPassword)
            {
                ViewBag.Error = "Las contraseñas no coinciden.";
                return View(model);
            }

            // Validar DNI máx 8 caracteres
            if (!string.IsNullOrEmpty(model.Dni) && model.Dni.Length > 8)
            {
                ViewBag.Error = "El DNI no puede tener más de 8 caracteres.";
                return View(model);
            }

            // Validar email: debe contener @ y terminar en .com
            if (!string.IsNullOrEmpty(model.Email))
            {
                if (!model.Email.Contains("@") || !model.Email.EndsWith(".com"))
                {
                    ViewBag.Error = "El email debe contener '@' y terminar en '.com'.";
                    return View(model);
                }
            }

            using (var conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();

                // Validar usuario único
                using (var cmdCheck = new SqlCommand(
                    "SELECT COUNT(*) FROM Usuarios WHERE Usuario=@Usuario", conn))
                {
                    cmdCheck.Parameters.AddWithValue("@Usuario", model.Username);
                    if ((int)cmdCheck.ExecuteScalar()! > 0)
                    {
                        ViewBag.Error = $"El usuario '{model.Username}' ya existe en el sistema.";
                        return View(model);
                    }
                }

                // Validar DNI único
                if (!string.IsNullOrWhiteSpace(model.Dni))
                {
                    using (var cmdDni = new SqlCommand(
                        "SELECT COUNT(*) FROM Usuarios WHERE Dni=@Dni", conn))
                    {
                        cmdDni.Parameters.AddWithValue("@Dni", model.Dni);
                        if ((int)cmdDni.ExecuteScalar()! > 0)
                        {
                            ViewBag.Error = $"El DNI '{model.Dni}' ya está registrado.";
                            return View(model);
                        }
                    }
                }

                // Validar email único
                if (!string.IsNullOrWhiteSpace(model.Email))
                {
                    using (var cmdEmail = new SqlCommand(
                        "SELECT COUNT(*) FROM Usuarios WHERE Email=@Email", conn))
                    {
                        cmdEmail.Parameters.AddWithValue("@Email", model.Email);
                        if ((int)cmdEmail.ExecuteScalar()! > 0)
                        {
                            ViewBag.Error = $"El email '{model.Email}' ya está registrado.";
                            return View(model);
                        }
                    }
                }

                string passwordHash = BCrypt.Net.BCrypt.HashPassword(model.Password);

                // Insertar en Usuarios
                string queryUsuario = @"INSERT INTO Usuarios
                    (Usuario, Contrasena, NombreCompleto, Dni, Email,
                     Telefono, Rol, FechaRegistro)
                    VALUES
                    (@Usuario, @Contrasena, @NombreCompleto, @Dni, @Email,
                     @Telefono, @Rol, @FechaRegistro)";

                using (var cmd = new SqlCommand(queryUsuario, conn))
                {
                    cmd.Parameters.AddWithValue("@Usuario", model.Username);
                    cmd.Parameters.AddWithValue("@Contrasena", passwordHash);
                    cmd.Parameters.AddWithValue("@NombreCompleto", model.NombreCompleto ?? "");
                    cmd.Parameters.AddWithValue("@Dni", model.Dni ?? "");
                    cmd.Parameters.AddWithValue("@Email", model.Email ?? "");
                    cmd.Parameters.AddWithValue("@Telefono", model.Telefono ?? "");
                    cmd.Parameters.AddWithValue("@Rol", model.Rol ?? "Miembro");
                    cmd.Parameters.AddWithValue("@FechaRegistro", model.FechaRegistro);
                    cmd.ExecuteNonQuery();
                }

                // Insertar en tabla según rol
                if (model.Rol == "Miembro" || model.Rol == "Administrador")
                {
                    // Obtener el ID del usuario creado
                    int usuarioId = 0;
                    using (var cmdGetId = new SqlCommand(
                        "SELECT Id FROM Usuarios WHERE Usuario=@Usuario", conn))
                    {
                        cmdGetId.Parameters.AddWithValue("@Usuario", model.Username);
                        var result = cmdGetId.ExecuteScalar();
                        if (result != null) usuarioId = (int)result;
                    }

                    // Verificar si ya existe como miembro
                    if (usuarioId > 0)
                    {
                        int existeMiembro = 0;
                        using (var cmdM = new SqlCommand(
                            "SELECT COUNT(*) FROM MiembrosGimnasio WHERE UsuarioId=@UsuarioId", conn))
                        {
                            cmdM.Parameters.AddWithValue("@UsuarioId", usuarioId);
                            existeMiembro = (int)cmdM.ExecuteScalar()!;
                        }

                        if (existeMiembro == 0)
                        {
                            using (var cmdM = new SqlCommand(
                                "INSERT INTO MiembrosGimnasio (UsuarioId) VALUES (@UsuarioId)", conn))
                            {
                                cmdM.Parameters.AddWithValue("@UsuarioId", usuarioId);
                                cmdM.ExecuteNonQuery();
                            }
                        }
                    }
                }
                else if (model.Rol == "Profesor")
                {
                    // Obtener el ID del usuario creado
                    using (var cmdGetId = new SqlCommand(
                        "SELECT Id FROM Usuarios WHERE Usuario=@Usuario", conn))
                    {
                        cmdGetId.Parameters.AddWithValue("@Usuario", model.Username);
                        var usuarioId = cmdGetId.ExecuteScalar();

                        if (usuarioId != null)
                        {
                            using (var cmdP = new SqlCommand(
                                "INSERT INTO Profesores (usuarioId) VALUES (@usuarioId)", conn))
                            {
                                cmdP.Parameters.AddWithValue("@usuarioId", usuarioId);
                                cmdP.ExecuteNonQuery();
                            }
                        }
                    }
                }
            }

            HttpContext.Session.SetString("MensajeExito",
                $"Usuario '{model.Username}' dado de alta como {model.Rol}.");

            return model.Rol switch
            {
                "Profesor" => RedirectToAction("Index", "Profesor"),
                "Administrador" => RedirectToAction("Lista", "Usuario"),
                _ => RedirectToAction("Index", "MiembroGimnasio")
            };
        }

        // ── EDITAR USUARIO ────────────────────────────────────────

        public IActionResult Edit(int id)
        {
            var logueado = HttpContext.Session.GetString("UsuarioLogueado");
            if (logueado == null) return RedirectToAction("Index");

            UsuarioViewModel? model = null;

            using (var conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                string query = @"SELECT Id, Usuario, ISNULL(NombreCompleto,''),
                                        ISNULL(Dni,''), ISNULL(Email,''),
                                        ISNULL(Telefono,''), ISNULL(Rol,'Miembro'),
                                        ISNULL(CAST(FechaRegistro AS NVARCHAR),'')
                                 FROM Usuarios WHERE Id = @Id";

                using (var cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@Id", id);
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            model = new UsuarioViewModel
                            {
                                Id = reader.GetInt32(0),
                                Username = reader.GetString(1),
                                NombreCompleto = reader.GetString(2),
                                Dni = reader.GetString(3),
                                Email = reader.GetString(4),
                                Telefono = reader.GetString(5),
                                Rol = reader.GetString(6),
                                FechaRegistro = reader.GetString(7) != ""
                                                 ? DateTime.Parse(reader.GetString(7))
                                                 : DateTime.Today
                            };
                        }
                    }
                }
            }

            if (model == null) return NotFound();
            return View(model);
        }

        [HttpPost]
        public IActionResult Edit(UsuarioViewModel model)
        {
            if (!string.IsNullOrEmpty(model.Dni) && model.Dni.Length > 8)
            {
                ViewBag.Error = "El DNI no puede tener más de 8 caracteres.";
                return View(model);
            }

            if (!string.IsNullOrEmpty(model.Email) &&
                (!model.Email.Contains("@") || !model.Email.EndsWith(".com")))
            {
                ViewBag.Error = "El email debe contener '@' y terminar en '.com'.";
                return View(model);
            }

            using (var conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();

                using (var cmdCheck = new SqlCommand(
                    "SELECT COUNT(*) FROM Usuarios WHERE Usuario=@Usuario AND Id<>@Id",
                    conn))
                {
                    cmdCheck.Parameters.AddWithValue("@Usuario", model.Username);
                    cmdCheck.Parameters.AddWithValue("@Id", model.Id);
                    if ((int)cmdCheck.ExecuteScalar()! > 0)
                    {
                        ViewBag.Error = $"El usuario '{model.Username}' ya existe.";
                        return View(model);
                    }
                }

                string updateQuery = @"UPDATE Usuarios
                    SET Usuario=@Usuario, NombreCompleto=@NombreCompleto,
                        Dni=@Dni, Email=@Email, Telefono=@Telefono,
                        Rol=@Rol, FechaRegistro=@FechaRegistro
                    WHERE Id=@Id";

                using (var cmd = new SqlCommand(updateQuery, conn))
                {
                    cmd.Parameters.AddWithValue("@Usuario", model.Username);
                    cmd.Parameters.AddWithValue("@NombreCompleto", model.NombreCompleto ?? "");
                    cmd.Parameters.AddWithValue("@Dni", model.Dni ?? "");
                    cmd.Parameters.AddWithValue("@Email", model.Email ?? "");
                    cmd.Parameters.AddWithValue("@Telefono", model.Telefono ?? "");
                    cmd.Parameters.AddWithValue("@Rol", model.Rol ?? "Miembro");
                    cmd.Parameters.AddWithValue("@FechaRegistro", model.FechaRegistro);
                    cmd.Parameters.AddWithValue("@Id", model.Id);
                    cmd.ExecuteNonQuery();
                }
            }

            HttpContext.Session.SetString("MensajeExito",
                $"Usuario '{model.Username}' actualizado correctamente.");
            return RedirectToAction("Lista");
        }

        // ── ELIMINAR USUARIO ──────────────────────────────────────

        [HttpPost]
        public IActionResult Delete(int id)
        {
            using (var conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();

                string username = "";
                string dni = "";
                string rol = "";

                using (var cmd = new SqlCommand(
                    "SELECT ISNULL(Usuario,''), ISNULL(Dni,''), ISNULL(Rol,'')" +
                    " FROM Usuarios WHERE Id=@Id", conn))
                {
                    cmd.Parameters.AddWithValue("@Id", id);
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            username = reader.GetString(0);
                            dni = reader.GetString(1);
                            rol = reader.GetString(2);
                        }
                    }
                }

                if ((rol == "Miembro" || rol == "Administrador") &&
                    !string.IsNullOrEmpty(dni))
                {
                    using (var cmd = new SqlCommand(
                        "DELETE FROM Inscripciones WHERE MiembroId IN " +
                        "(SELECT Id FROM MiembrosGimnasio WHERE Dni=@Dni)", conn))
                    { cmd.Parameters.AddWithValue("@Dni", dni); cmd.ExecuteNonQuery(); }

                    using (var cmd = new SqlCommand(
                        "DELETE FROM Membresias WHERE MiembroId IN " +
                        "(SELECT Id FROM MiembrosGimnasio WHERE Dni=@Dni)", conn))
                    { cmd.Parameters.AddWithValue("@Dni", dni); cmd.ExecuteNonQuery(); }

                    using (var cmd = new SqlCommand(
                        "DELETE FROM MiembrosGimnasio WHERE Dni=@Dni", conn))
                    { cmd.Parameters.AddWithValue("@Dni", dni); cmd.ExecuteNonQuery(); }
                }

                using (var cmd = new SqlCommand(
                    "DELETE FROM Usuarios WHERE Id=@Id", conn))
                { cmd.Parameters.AddWithValue("@Id", id); cmd.ExecuteNonQuery(); }
            }

            HttpContext.Session.SetString("MensajeExito",
                "Usuario eliminado correctamente.");
            return RedirectToAction("Lista");
        }

        public ActionResult Details(int id) => View();
    }
}
