using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Netix.Data;
using Netix.Models;

namespace Netix.Controllers;
[Authorize(Roles = "Administrador,Secretaria")]
public class PagosController : Controller
{
    private readonly NetixDbContext db;
    public PagosController(NetixDbContext db) => this.db = db;
    private static DateOnly Hoy => DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-4));

    // 1. FACTURAS E HISTORIAL
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        ViewBag.Historial = await (from p in db.Pagos.AsNoTracking()
                                   join f in db.Facturas.AsNoTracking() on p.FacturaId equals f.Id
                                   orderby p.Id descending
                                   select new PagoListado(p, f)).ToListAsync();
        return View(await db.Facturas.AsNoTracking().Include(f => f.Contrato)
            .Where(f => !f.Anulada && f.SaldoPendiente > 0).OrderBy(f => f.FechaVencimiento).ToListAsync());
    }
    [HttpGet]
    public IActionResult Historial() => RedirectToAction(nameof(Index), null, null, "historial");

    // 2. REGISTRO DE PAGOS
    [HttpGet]
    public async Task<IActionResult> Registrar(int id)
    {
        var f = await db.Facturas.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id && !x.Anulada && x.SaldoPendiente > 0);
        if (f == null) return NotFound();
        ViewBag.OperacionId = Guid.NewGuid();
        return View(new RegistroPago
        {
            FacturaId = f.Id,
            NumeroFactura = f.NumeroFactura,
            NombreCliente = f.ClienteNombres + " " + f.ClienteApellidos,
            CodigoServicio = f.CodigoServicio,
            SaldoPendiente = f.SaldoPendiente,
            MontoPagado = f.SaldoPendiente,
            FechaPago = Hoy.ToDateTime(TimeOnly.MinValue),
            AccionPago = "Registrar"
        });
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Registrar(int facturaId, Guid operacionId, decimal montoPagado, string formaPago, string? referenciaPago, bool confirmarPago)
    {
        referenciaPago = (referenciaPago ?? "").Trim();
        if (!ModelState.IsValid || !confirmarPago || operacionId == Guid.Empty || montoPagado <= 0 || decimal.Round(montoPagado, 2) != montoPagado ||
            formaPago is not ("Efectivo" or "Transferencia bancaria" or "Deposito bancario" or "Tarjeta") || referenciaPago.Length > 150 ||
            (formaPago is "Transferencia bancaria" or "Deposito bancario" && referenciaPago.Length == 0))
            return Error("Revise los datos del pago.");
        // Serializar lectura de saldo, verificación de operación y escritura.
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var previo = await db.Pagos.AsNoTracking().SingleOrDefaultAsync(p => p.OperacionId == operacionId);
        if (previo != null) return previo.FacturaId == facturaId && previo.Monto == montoPagado && previo.FormaPago == formaPago && previo.ReferenciaPago == referenciaPago ? RedirectToAction(nameof(Recibo), new { id = previo.Id }) : Error("La operación ya fue utilizada.");
        var f = await db.Facturas.SingleOrDefaultAsync(x => x.Id == facturaId);
        if (f == null || f.Anulada || montoPagado > f.SaldoPendiente) return Error("Factura no disponible o monto superior al saldo.");
        var pago = new Pago
        {
            FacturaId = f.Id,
            OperacionId = operacionId,
            Monto = montoPagado,
            FormaPago = formaPago,
            ReferenciaPago = referenciaPago,
            FechaPago = Hoy,
            FechaRegistroUtc = DateTime.UtcNow,
            UsuarioRegistro = User.Identity!.Name!
        };
        f.SaldoPendiente -= montoPagado;
        f.FechaPago = f.SaldoPendiente == 0 ? Hoy : null;
        db.Pagos.Add(pago);
        try { await db.SaveChangesAsync(); await tx.CommitAsync(); }
        catch (DbUpdateException) { return Error("No se confirmó el pago. Consulte el historial antes de repetirlo."); }
        return RedirectToAction(nameof(Recibo), new { id = pago.Id });
    }

    // 3. RECIBOS Y ANULACIONES
    [HttpGet]
    public async Task<IActionResult> Recibo(int id)
    {
        var item = await (from p in db.Pagos.AsNoTracking()
                          join f in db.Facturas.AsNoTracking() on p.FacturaId equals f.Id
                          where p.Id == id
                          select new PagoListado(p, f)).SingleOrDefaultAsync();
        return item == null ? NotFound() : View(item);
    }
    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Anular(int id, string? motivo)
    {
        motivo = (motivo ?? "").Trim();
        if (motivo.Length == 0 || motivo.Length > 500) return Error("Indique un motivo válido.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var p = await db.Pagos.SingleOrDefaultAsync(x => x.Id == id);
        if (p == null || p.Anulado) return Error("Pago no disponible.");
        var f = await db.Facturas.SingleAsync(x => x.Id == p.FacturaId);
        if (f.Anulada || f.SaldoPendiente + p.Monto > f.Total) return Error("No se puede revertir el saldo de esta factura.");
        f.SaldoPendiente += p.Monto;
        f.FechaPago = null;
        p.Anulado = true; p.MotivoAnulacion = motivo; p.FechaAnulacionUtc = DateTime.UtcNow; p.UsuarioAnulacion = User.Identity!.Name!;
        try { await db.SaveChangesAsync(); await tx.CommitAsync(); }
        catch (DbUpdateException) { return Error("No se confirmó la anulación. Consulte el historial."); }
        return RedirectToAction(nameof(Recibo), new { id });
    }
    private IActionResult Error(string mensaje) { TempData["ErrorPago"] = mensaje; return RedirectToAction(nameof(Index)); }
}
public sealed record PagoListado(Pago Pago, Factura Factura);
