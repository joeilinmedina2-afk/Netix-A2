using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Netix.Data;
using Netix.Models;
using Netix.Services;
using System.Data;

namespace Netix.Controllers;

[Authorize(Roles = "Administrador,Secretaria")]
public class FacturasController(NetixDbContext db, FacturacionService facturacion, IServiceScopeFactory scopes) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var hoy = FechaNetix.Hoy;
        ViewBag.Contratos = await db.Contratos.AsNoTracking()
            .Where(c => c.EstadoRegistro == "Activo" && c.FechaActivacion <= hoy && (c.FechaVencimiento == null || c.FechaVencimiento >= hoy))
            .OrderBy(c => c.ClienteNombres).ToListAsync();
        ViewBag.Zonas = await db.MikroTiks.AsNoTracking().Select(x => x.Nombre).Distinct().OrderBy(x => x).ToListAsync();
        return View(await db.Facturas.AsNoTracking().OrderByDescending(f => f.Id).ToListAsync());
    }

    // GENERACION MENSUAL INTERNA
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Generar(int contratoId, string periodo)
    {
        if (!DateOnly.TryParseExact(periodo + "-01", "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var mes)) return Error("Seleccione un período válido.");
        var resultado = await facturacion.GenerarAsync(contratoId, User.Identity?.Name ?? "", ct: HttpContext.RequestAborted, periodoSolicitado: mes);
        if (resultado.Factura is not { } f) return Error(resultado.Error);
        TempData["Exito"] = "Factura interna registrada: " + f.NumeroFactura;
        return RedirectToAction(nameof(Detalle), new { id = f.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Detalle(int id)
    {
        var f = await db.Facturas.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id);
        if (f == null) return NotFound();
        ViewBag.TienePagosVigentes = await db.Pagos.AnyAsync(p => p.FacturaId == id && !p.Anulado);
        ViewBag.Conceptos = await db.ConceptosFactura.AsNoTracking().Where(x => x.FacturaId == id).OrderBy(x => x.Id).ToListAsync();
        return View(f);
    }

    // VISTA PREVIA Y GENERACIÓN MASIVA
    private static bool PeriodoValido(string periodo, out DateOnly mes)
    {
        var hoy = FechaNetix.Hoy;
        var actual = new DateOnly(hoy.Year, hoy.Month, 1);
        return DateOnly.TryParseExact(periodo + "-01", "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out mes)
            && (mes == actual || mes == actual.AddMonths(1));
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Administrador")]
    public async Task<IActionResult> VistaPrevia(string periodo, string? zona)
    {
        if (!PeriodoValido(periodo, out var mes)) return BadRequest("Período inválido.");
        var ct = HttpContext.RequestAborted;
        var hoy = FechaNetix.Hoy;
        var contratos = await db.Contratos.AsNoTracking().Where(c => c.EstadoRegistro == "Activo" && c.FechaActivacion <= hoy && c.FechaInicioVigencia <= hoy && (c.FechaVencimiento == null || c.FechaVencimiento >= hoy) && db.Clientes.Any(x => x.Id == c.ClienteId && x.Activo)).OrderBy(c => c.Id).ToListAsync(ct);
        var existentes = await db.Facturas.AsNoTracking().Where(f => f.Periodo == mes).Select(f => f.ContratoId).ToListAsync(ct);
        var filas = new List<object>();
        decimal total = 0, mensualidades = 0, instalaciones = 0, cargos = 0, descuentos = 0;
        int evaluados = 0, repetidos = 0, omitidos = 0;
        foreach (var c in contratos)
        {
            var zonas = await db.ConexionesClientes.AsNoTracking().Where(x => x.ClienteId == c.ClienteId && x.PlanInternetId == c.PlanInternetId && x.Activa).Select(x => x.MikroTik.Nombre).Distinct().ToListAsync(ct);
            var nombre = zonas.Count == 1 ? zonas[0] : "Sin asignar";
            if (!string.IsNullOrEmpty(zona) && zona != nombre) continue;
            evaluados++;
            if (existentes.Contains(c.Id)) { repetidos++; continue; }
            using var scope = scopes.CreateScope();
            var servicio = scope.ServiceProvider.GetRequiredService<FacturacionService>();
            var r = await servicio.GenerarAsync(c.Id, User.Identity?.Name ?? "", ct: ct, periodoSolicitado: mes, vistaPrevia: true, zonaSolicitada: zona);
            if (r.Factura is not { } f) { omitidos++; continue; }
            var pendientes = await db.ConceptosFactura.AsNoTracking().Where(x => x.ContratoId == c.Id && x.FacturaId == null && !x.Cancelado).ToListAsync(ct);
            var instalacion = !await db.Facturas.AnyAsync(x => x.ContratoId == c.Id, ct) && c.CostoInstalacion > 0 ? c.CostoInstalacion : 0;
            mensualidades += c.Mensualidad; instalaciones += instalacion;
            cargos += pendientes.Where(x => x.Importe > 0).Sum(x => x.Importe);
            descuentos += pendientes.Where(x => x.Importe < 0).Sum(x => x.Importe);
            total += f.Total;
            filas.Add(new { id = c.Id, total = f.Total.ToString(System.Globalization.CultureInfo.InvariantCulture) });
        }
        return Json(new { evaluados, repetidos, omitidos, elegibles = filas.Count, total, mensualidades, instalaciones, cargos, descuentos, filas });
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Administrador")]
    public async Task<IActionResult> GenerarMasivo(string periodo, string? zona, bool confirmar, int[] ids, string[] importes)
    {
        if (!ModelState.IsValid || !confirmar || !PeriodoValido(periodo, out var mes) || ids.Length == 0 || ids.Length != importes.Length || ids.Distinct().Count() != ids.Length)
            return Error("Realice y confirme una vista previa válida.");
        var usuario = User.Identity?.Name;
        if (string.IsNullOrWhiteSpace(usuario)) return Forbid();
        var ct = HttpContext.RequestAborted;
        var hoy = FechaNetix.Hoy;
        int creadas = 0, omitidas = 0;
        for (int i = 0; i < ids.Length; i++)
        {
            ct.ThrowIfCancellationRequested();
            if (FechaNetix.Hoy != hoy) break;
            if (!decimal.TryParse(importes[i], System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var importe)) { omitidas++; continue; }
            using var scope = scopes.CreateScope();
            var servicio = scope.ServiceProvider.GetRequiredService<FacturacionService>();
            var resultado = await servicio.GenerarAsync(ids[i], usuario, ct: ct, periodoSolicitado: mes, zonaSolicitada: zona, totalEsperado: importe);
            if (resultado.Factura != null) creadas++; else omitidas++;
        }
        TempData["Exito"] = $"Generación masiva: {creadas} creadas, {omitidas} omitidas por cambios o validaciones, {ids.Length - creadas - omitidas} sin procesar.";
        return RedirectToAction(nameof(Index));
    }

    // ANULACIÓN CON AUDITORÍA
    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Anular(int id, string? motivo)
    {
        IActionResult Volver(string mensaje) { TempData["Error"] = mensaje; return RedirectToAction(nameof(Detalle), new { id }); }
        motivo = motivo?.Trim();
        if (string.IsNullOrWhiteSpace(motivo) || motivo.Length < 5 || motivo.Length > 500)
            return Volver("Indique un motivo de 5 a 500 caracteres.");
        var usuario = User.Identity?.Name;
        if (string.IsNullOrWhiteSpace(usuario)) return Forbid();
        var ct = HttpContext.RequestAborted;
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        try
        {
            var f = await db.Facturas.SingleOrDefaultAsync(x => x.Id == id, ct);
            if (f == null) return NotFound();
            if (f.Anulada) return Volver("La factura ya está anulada.");
            if (await db.Pagos.AnyAsync(p => p.FacturaId == id && !p.Anulado, ct) || f.SaldoPendiente != f.Total || f.FechaPago.HasValue)
                return Volver("Debe revisar o anular los pagos vigentes primero.");
            f.Anulada = true;
            f.FechaAnulacionUtc = DateTime.UtcNow;
            f.MotivoAnulacion = motivo;
            f.UsuarioAnulacion = usuario;
            f.SaldoPendiente = 0;
            f.FechaPago = null;
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            TempData["Exito"] = "Factura anulada: " + f.NumeroFactura;
            return RedirectToAction(nameof(Detalle), new { id });
        }
        catch (DbUpdateException)
        {
            return Volver("No se confirmó la anulación. Consulte el detalle antes de reintentar.");
        }
    }

    private IActionResult Error(string mensaje)
    {
        TempData["Error"] = mensaje;
        return RedirectToAction(nameof(Index));
    }
}
