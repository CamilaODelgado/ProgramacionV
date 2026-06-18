using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using ProgramacionV.Models;

namespace ProgramacionV.Controllers
{
    public class MembresiaController : Controller
    {
        private readonly IConfiguration _configuration;

        public MembresiaController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        private string GetConnectionString() =>
            _configuration.GetConnectionString("MiBaseLocal")!;

        public IActionResult Index()
        {
            var lista = new List<MembresiaViewModel>();

            using (var conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                string query = @"
                    SELECT mem.Id, mem.MiembroId, u.NombreCompleto, mem.Tipo, mem.Estado, mem.FechaVencimiento
                    FROM Membresias mem
                    INNER JOIN MiembrosGimnasio mg ON mem.MiembroId = mg.Id
                    INNER JOIN Usuarios u ON mg.UsuarioId = u.Id
                    ORDER BY u.NombreCompleto";

                using (var cmd = new SqlCommand(query, conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        lista.Add(new MembresiaViewModel
                        {
                            Id = reader.GetInt32(0),
                            MiembroId = reader.GetInt32(1),
                            NombreMiembro = reader.GetString(2),
                            Tipo = reader.GetString(3),
                            Estado = reader.GetString(4),
                            FechaVencimiento = reader.GetDateTime(5)
                        });
                    }
                }
            }

            return View(lista);
        }

        public IActionResult Create()
        {
            CargarMiembros();
            return View(new MembresiaViewModel { FechaVencimiento = DateTime.Today.AddMonths(1), Estado = "Activa" });
        }

        [HttpPost]
        public IActionResult Create(MembresiaViewModel model)
        {
            using (var conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                string query = "INSERT INTO Membresias (MiembroId, Tipo, Estado, FechaVencimiento) VALUES (@MiembroId, @Tipo, @Estado, @FechaVencimiento)";
                using (var cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@MiembroId", model.MiembroId);
                    cmd.Parameters.AddWithValue("@Tipo", model.Tipo);
                    cmd.Parameters.AddWithValue("@Estado", model.Estado);
                    cmd.Parameters.AddWithValue("@FechaVencimiento", model.FechaVencimiento);
                    cmd.ExecuteNonQuery();
                }
            }

            HttpContext.Session.SetString("MensajeExito", "Membresía creada correctamente.");
            return RedirectToAction("Index");
        }

        public IActionResult Edit(int id)
        {
            MembresiaViewModel? model = null;

            using (var conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                using (var cmd = new SqlCommand("SELECT Id, MiembroId, Tipo, Estado, FechaVencimiento FROM Membresias WHERE Id = @Id", conn))
                {
                    cmd.Parameters.AddWithValue("@Id", id);
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            model = new MembresiaViewModel
                            {
                                Id = reader.GetInt32(0),
                                MiembroId = reader.GetInt32(1),
                                Tipo = reader.GetString(2),
                                Estado = reader.GetString(3),
                                FechaVencimiento = reader.GetDateTime(4)
                            };
                        }
                    }
                }
            }

            if (model == null) return NotFound();
            CargarMiembros();
            return View(model);
        }

        [HttpPost]
        public IActionResult Edit(MembresiaViewModel model)
        {
            using (var conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                string query = "UPDATE Membresias SET MiembroId=@MiembroId, Tipo=@Tipo, Estado=@Estado, FechaVencimiento=@FechaVencimiento WHERE Id=@Id";
                using (var cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@MiembroId", model.MiembroId);
                    cmd.Parameters.AddWithValue("@Tipo", model.Tipo);
                    cmd.Parameters.AddWithValue("@Estado", model.Estado);
                    cmd.Parameters.AddWithValue("@FechaVencimiento", model.FechaVencimiento);
                    cmd.Parameters.AddWithValue("@Id", model.Id);
                    cmd.ExecuteNonQuery();
                }
            }

            HttpContext.Session.SetString("MensajeExito", "Membresía actualizada correctamente.");
            return RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult Delete(int id)
        {
            using (var conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                using (var cmd = new SqlCommand("DELETE FROM Membresias WHERE Id = @Id", conn))
                {
                    cmd.Parameters.AddWithValue("@Id", id);
                    cmd.ExecuteNonQuery();
                }
            }

            HttpContext.Session.SetString("MensajeExito", "Membresía eliminada correctamente.");
            return RedirectToAction("Index");
        }

        private void CargarMiembros()
        {
            var miembros = new List<MiembroGimnasioViewModel>();
            using (var conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                string query = @"
                    SELECT mg.Id, u.NombreCompleto
                    FROM MiembrosGimnasio mg
                    INNER JOIN Usuarios u ON mg.UsuarioId = u.Id
                    ORDER BY u.NombreCompleto";
                using (var cmd = new SqlCommand(query, conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                        miembros.Add(new MiembroGimnasioViewModel { Id = reader.GetInt32(0), Nombre = reader.GetString(1) });
                }
            }
            ViewBag.Miembros = miembros;
        }
    }
}