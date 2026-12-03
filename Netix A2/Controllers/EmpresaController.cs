using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Netix.Data;
using Netix.Models;
using Netix.Services;
namespace Netix.Controllers;
[Authorize(Roles = "Administrador")]
public class EmpresaController : Controller
{
    private readonly NetixDbContext _db;
    public EmpresaController(NetixDbContext db) => _db = db;
    [HttpGet]
    public async Task<IActionResult> Index() => View(await _db.Empresas.AsNoTracking().SingleOrDefaultAsync(e => e.Id == 1) ?? new Empresa());
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Index([Bind("NombreComercial,RazonSocial,Rnc,Telefono,WhatsApp,Correo,Direccion,RepresentanteLegal")] Empresa datos)
    {
        if (!ModelState.IsValid) return View(datos);
        var empresa = await _db.Empresas.FindAsync(1);
        if (empresa == null) { empresa = new Empresa(); _db.Empresas.Add(empresa); }
        empresa.NombreComercial = datos.NombreComercial.Trim();
        empresa.RazonSocial = datos.RazonSocial.Trim();
        empresa.Rnc = ValidacionesNetix.Normalizar(datos.Rnc);
        empresa.Telefono = ValidacionesNetix.Normalizar(datos.Telefono);
        empresa.WhatsApp = string.IsNullOrWhiteSpace(datos.WhatsApp) ? null : ValidacionesNetix.Normalizar(datos.WhatsApp);
        empresa.Correo = datos.Correo.Trim();
        empresa.Direccion = datos.Direccion.Trim();
        empresa.RepresentanteLegal = datos.RepresentanteLegal.Trim();
        empresa.FechaActualizacionUtc = DateTime.UtcNow;
        try { await _db.SaveChangesAsync(); }
        catch (DbUpdateException) { ModelState.AddModelError("", "No se pudo guardar. Recargue la página e intente nuevamente."); return View(datos); }
        TempData["Exito"] = "Datos de la empresa guardados correctamente.";
        return RedirectToAction(nameof(Index));
    }
}
