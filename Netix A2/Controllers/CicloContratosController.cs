using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Netix.Data;
using Netix.Models;
using Netix.Services;
using System.Data;

namespace Netix.Controllers;

[Authorize(Roles = "Administrador")]
[AutoValidateAntiforgeryToken]
public class CicloContratosController : Controller
{
    private readonly NetixDbContext db;
    public CicloContratosController(NetixDbContext db) => this.db = db;

    // 1. ACTIVACIÓN ADMINISTRATIVA
    [HttpPost]
    public async Task<IActionResult> Activar(int id, bool confirmarFirmas,
        string? firmante, string? lugar, DateOnly? firmaCliente, DateOnly? firmaEmpresa)
    {
        if (!ModelState.IsValid) return Aviso(id, "Revise los datos de firma.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var c = await db.Contratos.SingleOrDefaultAsync(x => x.Id == id);
        if (c == null) return NotFound();
        var errorIdentificacion = IdentificacionContrato.Error(c.ClienteTipoDocumento, c.ClienteDocumento);
        if (errorIdentificacion != null) return Aviso(id, "El documento del contrato no es válido. Finalice el borrador incorrecto y genere otro con los datos corregidos. " + errorIdentificacion);
        var hoy = FechaNetix.Hoy;
        if (c.EstadoRegistro != "Pendiente" || c.FechaInicioVigencia == null ||
            c.FechaActivacion == null || c.FechaInicioVigencia > hoy ||
            c.FechaActivacion > hoy || c.FechaActivacion < c.FechaInicioVigencia ||
            (c.FechaVencimiento.HasValue && c.FechaVencimiento.Value < hoy))
            return Aviso(id, "El contrato no está pendiente o no se encuentra dentro de su vigencia.");
        if (!confirmarFirmas || string.IsNullOrWhiteSpace(firmante) ||
            string.IsNullOrWhiteSpace(lugar) || firmante.Length > 4000 || lugar.Length > 4000 ||
            firmaCliente == null || firmaEmpresa == null ||
            firmaCliente < c.FechaContrato || firmaEmpresa < c.FechaContrato ||
            firmaCliente > hoy || firmaEmpresa > hoy)
            return Aviso(id, "Confirme las firmas y aceptaciones reales y registre fechas válidas.");
        if (!await db.Clientes.AnyAsync(x => x.Id == c.ClienteId && x.Activo))
            return Aviso(id, "El cliente no está activo.");
        c.NombreFirmanteCliente = firmante.Trim();
        c.LugarFirma = lugar.Trim();
        c.FechaFirmaCliente = firmaCliente;
        c.FechaFirmaEmpresa = firmaEmpresa;
        c.AceptaCondiciones = true;
        c.AceptaPoliticaDatos = true;
        c.EstadoRegistro = "Activo";
        return await Guardar(tx, id, "Contrato activado administrativamente.");
    }

    // 2. FINALIZACIÓN SIN ELIMINAR EL HISTORIAL
    [HttpPost]
    public async Task<IActionResult> Finalizar(int id, bool confirmar)
    {
        if (!confirmar) return Aviso(id, "Confirme la finalización.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var c = await db.Contratos.SingleOrDefaultAsync(x => x.Id == id);
        if (c == null) return NotFound();
        if (c.EstadoRegistro is not ("Activo" or "Pendiente"))
            return Aviso(id, "El contrato ya está finalizado o tiene un estado no válido.");
        c.EstadoRegistro = "Finalizado";
        return await Guardar(tx, id, "Contrato finalizado. Se conserva su historial.");
    }

    // 3. RENOVACIÓN MEDIANTE UN NUEVO CONTRATO
    [HttpPost]
    public async Task<IActionResult> Renovar(int id, bool confirmar)
    {
        if (!confirmar) return Aviso(id, "Confirme las condiciones de renovación.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var anterior = await db.Contratos.SingleOrDefaultAsync(x => x.Id == id);
        if (anterior == null) return NotFound();
        var hoy = FechaNetix.Hoy;
        if (anterior.EstadoRegistro != "Activo" || anterior.FechaVencimiento == null ||
            anterior.FechaVencimiento >= hoy || anterior.RenovacionContrato is not ("Automatica" or "Acuerdo") ||
            anterior.DuracionContrato is not ("6" or "12" or "24"))
            return Aviso(id, "Solo se pueden renovar contratos activos de plazo fijo ya vencidos que admitan renovación.");
        if (!await db.Clientes.AnyAsync(x => x.Id == anterior.ClienteId && x.Activo) ||
            !await db.PlanesInternet.AnyAsync(x => x.Id == anterior.PlanInternetId && x.Disponible))
            return Aviso(id, "El cliente o el plan no están disponibles.");
        var errorIdentificacion = IdentificacionContrato.Error(anterior.ClienteTipoDocumento, anterior.ClienteDocumento);
        if (errorIdentificacion != null) return Aviso(id, errorIdentificacion);
        var nuevo = (Contrato)db.Entry(anterior).CurrentValues.ToObject();
        nuevo.Id = 0;
        nuevo.FechaCreacionUtc = DateTime.UtcNow;
        nuevo.FechaContrato = hoy;
        nuevo.FechaInicioVigencia = hoy;
        nuevo.FechaActivacion = hoy;
        nuevo.FechaVencimiento = FechaNetix.Vencimiento(hoy, int.Parse(nuevo.DuracionContrato));
        nuevo.EstadoRegistro = "Pendiente";
        nuevo.FechaFirmaCliente = null;
        nuevo.FechaFirmaEmpresa = null;
        nuevo.NombreFirmanteCliente = "";
        nuevo.LugarFirma = "";
        nuevo.AceptaCondiciones = false;
        nuevo.AceptaPoliticaDatos = false;
        nuevo.CostoInstalacion = 0;
        anterior.EstadoRegistro = "Finalizado";
        db.Contratos.Add(nuevo);
        try
        {
            await db.SaveChangesAsync();
            await tx.CommitAsync();
        }
        catch (DbUpdateException)
        {
            return Aviso(id, "No se pudo renovar el contrato.");
        }
        TempData["Exito"] = "Renovación registrada como contrato pendiente: " + nuevo.NumeroContrato;
        return RedirectToAction("Detalle", "Contratos", new { id = nuevo.Id });
    }

    // 4. GUARDADO Y AVISOS
    private async Task<IActionResult> Guardar(Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction tx,
        int id, string mensaje)
    {
        try
        {
            await db.SaveChangesAsync();
            await tx.CommitAsync();
        }
        catch (DbUpdateException)
        {
            return Aviso(id, "No se pudo actualizar el contrato. Inténtelo nuevamente.");
        }
        TempData["Exito"] = mensaje;
        return RedirectToAction("Detalle", "Contratos", new { id });
    }

    private IActionResult Aviso(int id, string mensaje)
    {
        TempData["Error"] = mensaje;
        return RedirectToAction("Detalle", "Contratos", new { id });
    }
}
