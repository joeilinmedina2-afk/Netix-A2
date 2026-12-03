
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Netix.Data;
using Netix.Models;

namespace Netix.Controllers
{
    [Authorize(Roles = "Administrador,Secretaria")]
    public class PlanesController : Controller
    {
        private readonly NetixDbContext _context;

        public PlanesController(NetixDbContext context)
        {
            _context = context;
        }

        // LISTADO DE PLANES
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var planes = await _context.PlanesInternet
                .AsNoTracking()
                .OrderBy(p => p.Nombre)
                .ToListAsync();

            return View(planes);
        }

        // CONSULTAR PLANES DISPONIBLES PARA CLIENTES
        [HttpGet]
        public async Task<IActionResult> Disponibles()
        {
            var planes = await _context.PlanesInternet
                .AsNoTracking()
                .Where(p => p.Disponible)
                .OrderBy(p => p.Nombre)
                .Select(p => new
                {
                    p.Id,
                    p.Nombre,
                    p.Precio,
                    p.Perfil,
                    p.VelocidadBajada,
                    p.VelocidadSubida
                })
                .ToListAsync();

            return Json(planes);
        }

        // ABRIR FORMULARIO PARA CREAR
        [Authorize(Roles = "Administrador")]
        [HttpGet]
        public IActionResult Crear()
        {
            return View(new PlanInternet());
        }

        // GUARDAR NUEVO PLAN
        [Authorize(Roles = "Administrador")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Crear(PlanInternet modelo)
        {
            if (string.IsNullOrWhiteSpace(modelo.Nombre))
            {
                ModelState.AddModelError(
                    "Nombre",
                    "Debe escribir el nombre del plan.");
            }

            if (modelo.Precio < 0)
            {
                ModelState.AddModelError(
                    "Precio",
                    "El precio no puede ser negativo.");
            }

            if (!ModelState.IsValid)
            {
                return View(modelo);
            }

            modelo.Nombre = modelo.Nombre.Trim();
            modelo.Id = 0;

            _context.PlanesInternet.Add(modelo);
            await _context.SaveChangesAsync();

            TempData["Mensaje"] =
                "El plan PPPoE fue registrado correctamente en NetixDB.";

            return RedirectToAction(nameof(Index));
        }

        // ABRIR FORMULARIO PARA EDITAR
        [Authorize(Roles = "Administrador")]
        [HttpGet]
        public async Task<IActionResult> Editar(int id)
        {
            var plan = await _context.PlanesInternet
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == id);

            if (plan == null)
            {
                return NotFound();
            }

            return View(plan);
        }

        // GUARDAR CAMBIOS DEL PLAN
        [Authorize(Roles = "Administrador")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Editar(
            int id,
            PlanInternet modelo)
        {
            if (id != modelo.Id)
            {
                return BadRequest();
            }

            if (string.IsNullOrWhiteSpace(modelo.Nombre))
            {
                ModelState.AddModelError(
                    "Nombre",
                    "Debe escribir el nombre del plan.");
            }

            if (modelo.Precio < 0)
            {
                ModelState.AddModelError(
                    "Precio",
                    "El precio no puede ser negativo.");
            }

            if (!ModelState.IsValid)
            {
                return View(modelo);
            }

            var plan = await _context.PlanesInternet
                .FirstOrDefaultAsync(p => p.Id == id);

            if (plan == null)
            {
                return NotFound();
            }

            modelo.Nombre = modelo.Nombre.Trim();

            _context.Entry(plan).CurrentValues.SetValues(modelo);
            await _context.SaveChangesAsync();

            TempData["Mensaje"] =
                "El plan PPPoE fue actualizado correctamente.";

            return RedirectToAction(nameof(Index));
        }

        // ELIMINAR PLAN
        [Authorize(Roles = "Administrador")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Eliminar(int id)
        {
            var plan = await _context.PlanesInternet
                .FirstOrDefaultAsync(p => p.Id == id);

            if (plan == null)
            {
                return NotFound();
            }

            bool tieneConexiones =
                await _context.ConexionesClientes
                    .AnyAsync(c => c.PlanInternetId == id);

            if (tieneConexiones)
            {
                TempData["Mensaje"] =
                    "No se puede eliminar este plan porque tiene clientes asociados.";

                return RedirectToAction(nameof(Index));
            }

            _context.PlanesInternet.Remove(plan);
            await _context.SaveChangesAsync();

            TempData["Mensaje"] =
                "El plan PPPoE fue eliminado correctamente.";

            return RedirectToAction(nameof(Index));
        }
    }
}
