
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Netix.Data;
using Netix.Models;
using Netix.Services;

namespace Netix.Controllers
{
    [Authorize(Roles = "Administrador")]
    public class MikroTiksController : Controller
    {
        private readonly NetixDbContext _context;
        private readonly MikroTikApiService _mikroTikApi;

        public MikroTiksController(
            NetixDbContext context,
            MikroTikApiService mikroTikApi)
        {
            _context = context;
            _mikroTikApi = mikroTikApi;
        }

        // Mostrar los MikroTik registrados.
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var servidores = await _context.MikroTiks
                .AsNoTracking()
                .OrderBy(m => m.Nombre)
                .ToListAsync();

            return Json(servidores.Select(m => new
            {
                m.Id,
                m.Nombre,
                m.DireccionIP,
                m.Zona,
                m.PuertoAPI,
                m.UsarApiSSL,
                m.Activo
            }));
        }

        // Registrar un MikroTik.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Registrar(
            string nombre,
            string direccionIP)
        {
            nombre = nombre?.Trim() ?? "";
            direccionIP = direccionIP?.Trim() ?? "";

            if (string.IsNullOrWhiteSpace(nombre) ||
                string.IsNullOrWhiteSpace(direccionIP))
            {
                return BadRequest(
                    "El nombre y la dirección IP son obligatorios.");
            }

            bool existe = await _context.MikroTiks
                .AnyAsync(m => m.DireccionIP == direccionIP);

            if (existe)
            {
                return BadRequest(
                    "Este MikroTik ya está registrado.");
            }

            var mikrotik = new MikroTik
            {
                Nombre = nombre,
                DireccionIP = direccionIP,
                Usuario = "admin",
                Zona = "Principal",
                PuertoAPI = 8728,
                UsarApiSSL = false,
                ControlPPPoE = true,
                Activo = true
            };

            _context.MikroTiks.Add(mikrotik);
            await _context.SaveChangesAsync();

            return Ok(new
            {
                mensaje = "MikroTik registrado correctamente.",
                mikrotik.Id,
                mikrotik.Nombre
            });
        }

        // Comprobar conexión TCP.
        [HttpGet]
        public async Task<IActionResult> ProbarConexion()
        {
            const string direccionIP = "192.168.0.2";
            const int puerto = 8728;

            bool conectado =
                await _mikroTikApi.ProbarConexionAsync(
                    direccionIP, puerto);

            if (conectado)
            {
                return Ok(new
                {
                    mensaje = "Conexión TCP con MikroTik exitosa.",
                    direccionIP,
                    puerto
                });
            }

            return StatusCode(503, new
            {
                mensaje = "No se pudo conectar con MikroTik.",
                direccionIP,
                puerto
            });
        }

        // Mostrar el formulario de autenticación.
        [HttpGet]
        public IActionResult ProbarAutenticacion()
        {
            return View();
        }

        // Probar usuario y contraseña del MikroTik.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ProbarAutenticacion(
            string usuario,
            string contrasena)
        {
            if (string.IsNullOrWhiteSpace(usuario))
            {
                return BadRequest(
                    "Debes indicar un usuario.");
            }

            try
            {
                string identidad =
                    await _mikroTikApi.ConsultarIdentidadAsync(
                        "192.168.0.2",
                        8728,
                        usuario,
                        contrasena ?? "");

                return Ok(new
                {
                    mensaje = "Autenticación exitosa.",
                    identidad
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    mensaje = "No se pudo autenticar.",
                    detalle = ex.Message
                });
            }
        }

        // Mostrar el formulario para consultar PPPoE.
        [HttpGet]
        public IActionResult UsuariosPPPoE()
        {
            return View();
        }

        // Consultar usuarios PPPoE existentes.
        // Solo lectura: no modifica el MikroTik.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UsuariosPPPoE(
            string usuario,
            string contrasena)
        {
            if (string.IsNullOrWhiteSpace(usuario))
            {
                return BadRequest(
                    "Debes indicar el usuario del MikroTik.");
            }

            try
            {
                var usuarios =
                    await _mikroTikApi.ConsultarUsuariosPPPoEAsync(
                        "192.168.0.2",
                        8728,
                        usuario,
                        contrasena ?? "");

                return Ok(new
                {
                    mensaje = "Consulta PPPoE exitosa.",
                    total = usuarios.Count,
                    usuarios
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    mensaje = "No se pudieron consultar los usuarios PPPoE.",
                    detalle = ex.Message
                });
            }
        }
    }
}
