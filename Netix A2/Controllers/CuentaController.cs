using System.Linq;
using System.Text.RegularExpressions;
using System.Security.Cryptography;
using System.Text;
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Netix.Data;
using Netix.Models;

namespace Netix.Controllers
{
    public class CuentaController : Controller
    {
        private readonly NetixDbContext _context;
        private readonly PasswordHasher<UsuarioSistema> _passwordHasher = new();

        public CuentaController(NetixDbContext context)
        {
            _context = context;
        }

        // CONFIGURACIÓN INICIAL
        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> ConfigurarAdmin()
        {
            if (await _context.UsuariosSistema.AnyAsync())
                return RedirectToAction(nameof(Ingresar));

            return View();
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfigurarAdmin(string password, string confirmarPassword)
        {
            if (await _context.UsuariosSistema.AnyAsync())
                return RedirectToAction(nameof(Ingresar));

            if (string.IsNullOrWhiteSpace(password) || password.Length < 12)
                ModelState.AddModelError("", "La contraseña debe tener al menos 12 caracteres.");

            if (password != confirmarPassword)
                ModelState.AddModelError("", "Las contraseñas no coinciden.");

            if (!ModelState.IsValid)
                return View();

            var usuario = new UsuarioSistema
            {
                NombreUsuario = "Admin",
                Rol = "Administrador",
                Activo = true,
                FechaCreacion = DateTime.UtcNow
            };

            usuario.PasswordHash = _passwordHasher.HashPassword(usuario, password);
            _context.UsuariosSistema.Add(usuario);
            try { await _context.SaveChangesAsync(); }
            catch (DbUpdateException) { return RedirectToAction(nameof(Ingresar)); }

            TempData["Mensaje"] = "Administrador creado correctamente. Ya puedes iniciar sesión.";
            return RedirectToAction(nameof(Ingresar));
        }

        // INICIO DE SESIÓN
        [AllowAnonymous]
        [HttpGet]
        public IActionResult Ingresar()
        {
            return View();
        }

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ingresar(string nombreUsuario, string password)
        {
            var usuario = await _context.UsuariosSistema
                .FirstOrDefaultAsync(u => u.NombreUsuario == nombreUsuario && u.Activo);

            if (usuario == null ||
                _passwordHasher.VerifyHashedPassword(usuario, usuario.PasswordHash, password ?? "")
                    == PasswordVerificationResult.Failed)
            {
                ModelState.AddModelError("", "Usuario o contraseña incorrectos.");
                return View();
            }

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
                new Claim(ClaimTypes.Name, usuario.NombreUsuario),
                new Claim(ClaimTypes.Role, usuario.Rol),
                new Claim("Netix.VersionSesion", Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(usuario.PasswordHash))))
            };

            var identidad = new ClaimsIdentity(
                claims, CookieAuthenticationDefaults.AuthenticationScheme);

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identidad));

            return RedirectToAction("Index", "Inicio");
        }

        // COMPATIBILIDAD CON LA CREACIÓN ORIGINAL
        [Authorize(Roles = "Administrador", Policy = "AdministradorPrincipal")]
        [HttpGet]
        public async Task<IActionResult> CrearSecretaria()
        {
            if (await _context.UsuariosSistema.AnyAsync(u => u.NombreUsuario == "Secretaria"))
            {
                TempData["Mensaje"] = "La cuenta Secretaria ya existe.";
                return RedirectToAction("Index", "Inicio");
            }

            return View();
        }

        [Authorize(Roles = "Administrador", Policy = "AdministradorPrincipal")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CrearSecretaria(string password, string confirmarPassword)
        {
            if (await _context.UsuariosSistema.AnyAsync(u => u.NombreUsuario == "Secretaria"))
            {
                ModelState.AddModelError("", "La cuenta Secretaria ya existe.");
                return View();
            }

            if (string.IsNullOrWhiteSpace(password) || password.Length < 12)
                ModelState.AddModelError("", "La contraseña debe tener al menos 12 caracteres.");

            if (password != confirmarPassword)
                ModelState.AddModelError("", "Las contraseñas no coinciden.");

            if (!ModelState.IsValid)
                return View();

            var usuario = new UsuarioSistema
            {
                NombreUsuario = "Secretaria",
                Rol = "Secretaria",
                Activo = true,
                FechaCreacion = DateTime.UtcNow
            };

            usuario.PasswordHash = _passwordHasher.HashPassword(usuario, password);
            _context.UsuariosSistema.Add(usuario);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError("", "No se pudo crear la cuenta. Comprueba si ya existe.");
                return View();
            }

            TempData["Mensaje"] = "Cuenta Secretaria creada correctamente.";
            return RedirectToAction("Index", "Inicio");
        }

        // GESTIÓN DE USUARIOS
        [Authorize(Roles = "Administrador", Policy = "AdministradorPrincipal")]
        [HttpGet]
        public async Task<IActionResult> Usuarios()
        {
            var usuarios = await _context.UsuariosSistema.AsNoTracking()
                .OrderBy(u => u.NombreUsuario).Select(u => new UsuarioSistema
                {
                    Id = u.Id,
                    NombreUsuario = u.NombreUsuario,
                    Rol = u.Rol,
                    Activo = u.Activo,
                    FechaCreacion = u.FechaCreacion
                }).ToListAsync();
            return View("~/Views/Cuenta/Usuarios.cshtml", usuarios);
        }

        [Authorize(Roles = "Administrador", Policy = "AdministradorPrincipal")]
        [HttpGet]
        public IActionResult NuevoUsuario() => View("~/Views/Cuenta/NuevoUsuario.cshtml");

        [Authorize(Roles = "Administrador", Policy = "AdministradorPrincipal")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> NuevoUsuario(string nombreUsuario, string rol, string password, string confirmarPassword)
        {
            nombreUsuario = (nombreUsuario ?? "").Trim();
            if (string.Equals(nombreUsuario, "Admin", StringComparison.OrdinalIgnoreCase))
                ModelState.AddModelError("", "El nombre Admin está reservado.");
            if (!Regex.IsMatch(nombreUsuario, @"^[a-zA-Z0-9_.-]{3,50}$"))
                ModelState.AddModelError("", "El usuario debe tener entre 3 y 50 caracteres: letras, números, punto, guion o guion bajo.");
            if (rol != "Secretaria")
                ModelState.AddModelError("", "Seleccione un rol válido.");
            ValidarPassword(password, confirmarPassword);
            if (await _context.UsuariosSistema.AnyAsync(u => u.NombreUsuario.ToUpper() == nombreUsuario.ToUpper()))
                ModelState.AddModelError("", "El nombre de usuario ya existe.");
            if (!ModelState.IsValid) return View("~/Views/Cuenta/NuevoUsuario.cshtml");
            var usuario = new UsuarioSistema { NombreUsuario = nombreUsuario, Rol = rol, Activo = true, FechaCreacion = DateTime.UtcNow };
            usuario.PasswordHash = _passwordHasher.HashPassword(usuario, password);
            _context.UsuariosSistema.Add(usuario);
            try { await _context.SaveChangesAsync(); }
            catch (DbUpdateException)
            {
                ModelState.AddModelError("", "No se pudo guardar el usuario.");
                return View("~/Views/Cuenta/NuevoUsuario.cshtml");
            }
            TempData["Mensaje"] = "Usuario creado correctamente.";
            return RedirectToAction(nameof(Usuarios));
        }

        // ACTIVACIÓN Y DESACTIVACIÓN
        [Authorize(Roles = "Administrador", Policy = "AdministradorPrincipal")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CambiarEstado(int id, bool activo)
        {
            if (User.FindFirstValue(ClaimTypes.NameIdentifier) == id.ToString())
                return Forbid();
            await using var transaccion = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            var usuario = await _context.UsuariosSistema.FindAsync(id);
            if (usuario == null) return NotFound();
            if (string.Equals(usuario.NombreUsuario, "Admin", StringComparison.OrdinalIgnoreCase))
                return Forbid();
            if (!ModelState.IsValid) return BadRequest();
            if (!activo && usuario.Rol == "Administrador" && usuario.Activo &&
                !await _context.UsuariosSistema.AnyAsync(u => u.Id != id && u.Activo && u.Rol == "Administrador"))
            {
                TempData["Error"] = "Debe permanecer al menos un administrador activo.";
                return RedirectToAction(nameof(Usuarios));
            }
            usuario.Activo = activo;
            await _context.SaveChangesAsync();
            await transaccion.CommitAsync();
            TempData["Mensaje"] = activo ? "Cuenta activada." : "Cuenta desactivada.";
            return RedirectToAction(nameof(Usuarios));
        }

        // CAMBIO DE CONTRASEÑA
        [Authorize(Roles = "Administrador", Policy = "AdministradorPrincipal")]
        [HttpGet]
        public async Task<IActionResult> CambiarPassword(int id)
        {
            var usuario = await _context.UsuariosSistema.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id);
            if (usuario == null) return NotFound();
            ViewBag.UsuarioId = id;
            ViewBag.NombreUsuario = usuario.NombreUsuario;
            return View("~/Views/Cuenta/CambiarPassword.cshtml");
        }

        [Authorize(Roles = "Administrador", Policy = "AdministradorPrincipal")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CambiarPassword(int id, string passwordActual, string password, string confirmarPassword)
        {
            var usuario = await _context.UsuariosSistema.FindAsync(id);
            if (usuario == null) return NotFound();
            ViewBag.UsuarioId = id;
            ViewBag.NombreUsuario = usuario.NombreUsuario;
            var administrador = await _context.UsuariosSistema.FindAsync(int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!));
            if (administrador == null || _passwordHasher.VerifyHashedPassword(administrador, administrador.PasswordHash, passwordActual ?? "") == PasswordVerificationResult.Failed)
                ModelState.AddModelError("", "La contraseña actual del administrador es incorrecta.");
            ValidarPassword(password, confirmarPassword);
            if (!ModelState.IsValid) return View("~/Views/Cuenta/CambiarPassword.cshtml");
            usuario.PasswordHash = _passwordHasher.HashPassword(usuario, password);
            await _context.SaveChangesAsync();
            if (administrador!.Id == id)
            {
                await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                TempData["Mensaje"] = "Contraseña actualizada. Inicie sesión nuevamente.";
                return RedirectToAction(nameof(Ingresar));
            }
            TempData["Mensaje"] = "Contraseña actualizada.";
            return RedirectToAction(nameof(Usuarios));
        }

        private void ValidarPassword(string password, string confirmarPassword)
        {
            if (string.IsNullOrWhiteSpace(password) || password.Length < 12 || password.Length > 128)
                ModelState.AddModelError("", "La contraseña debe tener entre 12 y 128 caracteres.");
            if (password != confirmarPassword)
                ModelState.AddModelError("", "Las contraseñas no coinciden.");
        }

        // CIERRE DE SESIÓN
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Salir()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction(nameof(Ingresar));
        }

        [AllowAnonymous]
        [HttpGet]
        public IActionResult AccesoDenegado()
        {
            return Content("No tienes permisos para acceder a esta sección.");
        }
    }
}
