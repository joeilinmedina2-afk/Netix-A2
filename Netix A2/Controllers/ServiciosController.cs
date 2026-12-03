using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Netix.Data;
using Netix.Models;

namespace Netix.Controllers
{
    [Authorize(Roles = "Administrador,Secretaria")]
    public class ServiciosController : Controller
    {
        private readonly NetixDbContext _context;
        public ServiciosController(NetixDbContext context) => _context = context;

        [HttpGet]
        public async Task<IActionResult> Index() => View(await _context.Servicios.AsNoTracking().OrderBy(s => s.Nombre).ToListAsync());

        [Authorize(Roles = "Administrador")]
        [HttpGet]
        public IActionResult Crear() => View(new Servicio());

        [Authorize(Roles = "Administrador")]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Crear([Bind("Nombre,DescripcionFactura")] Servicio modelo)
        {
            Normalizar(modelo);
            if (!ModelState.IsValid) return View(modelo);
            _context.Servicios.Add(modelo);
            await _context.SaveChangesAsync();
            TempData["Mensaje"] = "El servicio fue registrado correctamente.";
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Administrador")]
        [HttpGet]
        public async Task<IActionResult> Editar(int id)
        {
            var servicio = await _context.Servicios.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id);
            if (servicio == null) return NotFound();
            return View(servicio);
        }

        [Authorize(Roles = "Administrador")]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Editar(int id, [Bind("Id,Nombre,DescripcionFactura")] Servicio modelo)
        {
            if (id != modelo.Id) return BadRequest();
            Normalizar(modelo);
            if (!ModelState.IsValid) return View(modelo);
            var servicio = await _context.Servicios.FindAsync(id);
            if (servicio == null) return NotFound();
            servicio.Nombre = modelo.Nombre;
            servicio.DescripcionFactura = modelo.DescripcionFactura;
            await _context.SaveChangesAsync();
            TempData["Mensaje"] = "El servicio fue actualizado correctamente.";
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Administrador")]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Eliminar(int id)
        {
            var servicio = await _context.Servicios.FindAsync(id);
            if (servicio == null) return NotFound();
            _context.Servicios.Remove(servicio);
            try { await _context.SaveChangesAsync(); }
            catch (DbUpdateException) { TempData["Error"] = "No se pudo eliminar el servicio. Puede estar asociado a otros registros."; return RedirectToAction(nameof(Index)); }
            TempData["Mensaje"] = "El servicio fue eliminado correctamente.";
            return RedirectToAction(nameof(Index));
        }

        private void Normalizar(Servicio modelo)
        {
            modelo.Nombre = (modelo.Nombre ?? "").Trim();
            modelo.DescripcionFactura = modelo.DescripcionFactura?.Trim();
            if (string.IsNullOrWhiteSpace(modelo.Nombre)) ModelState.AddModelError(nameof(modelo.Nombre), "Debe escribir el nombre del servicio.");
        }
    }
}
