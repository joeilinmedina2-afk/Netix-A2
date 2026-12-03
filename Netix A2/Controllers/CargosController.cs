using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Netix.Data;
using Netix.Models;
using System.Data;
namespace Netix.Controllers;

[Authorize(Roles = "Administrador")]
public class CargosController(NetixDbContext db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        ViewBag.Contratos = await db.Contratos.AsNoTracking().Where(x => x.EstadoRegistro == "Activo").OrderBy(x => x.ClienteNombres).ToListAsync();
        return View(await db.ConceptosFactura.AsNoTracking().Where(x => x.FacturaId == null).OrderByDescending(x => x.Id).ToListAsync());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(int contratoId, string tipo, string descripcion, decimal importe, Guid operacionId)
    {
        descripcion = descripcion?.Trim() ?? "";
        if (!ModelState.IsValid || operacionId == Guid.Empty || tipo is not ("Reconexion" or "Servicio" or "Descuento") || descripcion.Length < 5 || descripcion.Length > 250 || importe <= 0 || importe > 999999999m || decimal.Round(importe, 2) != importe)
            return Volver("Revise los datos del cargo.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if (await db.ConceptosFactura.AnyAsync(x => x.OperacionId == operacionId)) return Volver("Esta operación ya fue registrada.");
        if (!await db.Contratos.AnyAsync(x => x.Id == contratoId && x.EstadoRegistro == "Activo")) return Volver("Contrato no activo.");
        db.ConceptosFactura.Add(new() { ContratoId = contratoId, Tipo = tipo, Descripcion = descripcion, Importe = tipo == "Descuento" ? -importe : importe, OperacionId = operacionId, Usuario = User.Identity?.Name ?? "" });
        try { await db.SaveChangesAsync(); await tx.CommitAsync(); }
        catch (DbUpdateException) { return Volver("No se confirmó el registro. Consulte el listado."); }
        return Volver("Concepto registrado para la siguiente factura.", true);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancelar(int id, string motivo)
    {
        motivo = motivo?.Trim() ?? "";
        if (motivo.Length < 5 || motivo.Length > 500) return Volver("Indique un motivo válido.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var c = await db.ConceptosFactura.SingleOrDefaultAsync(x => x.Id == id);
        if (c == null || c.FacturaId != null || c.Cancelado) return Volver("El concepto ya no está pendiente.");
        c.Cancelado = true; c.MotivoCancelacion = motivo; c.FechaCancelacionUtc = DateTime.UtcNow; c.UsuarioCancelacion = User.Identity?.Name ?? "";
        try { await db.SaveChangesAsync(); await tx.CommitAsync(); }
        catch (DbUpdateException) { return Volver("No se confirmó la cancelación."); }
        return Volver("Concepto cancelado.", true);
    }
    private IActionResult Volver(string mensaje, bool exito = false)
    { TempData[exito ? "Exito" : "Error"] = mensaje; return RedirectToAction(nameof(Index)); }
}
