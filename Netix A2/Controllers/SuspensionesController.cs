using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Netix.Data;
using Netix.Models;
using Netix.Services;
using System.Data;
using Microsoft.AspNetCore.DataProtection;
namespace Netix.Controllers;
[Authorize(Roles = "Administrador")]
public class SuspensionesController(NetixDbContext db, MikroTikApiService api, IDataProtectionProvider proteccion) : Controller
{
    // 1. CONSULTA DE SERVICIOS Y DEUDAS
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var hoy = FechaNetix.Hoy;
        var contratos = await db.Contratos.AsNoTracking().ToListAsync();
        var solicitudes = await db.SuspensionesServicio.AsNoTracking().OrderByDescending(s => s.Id).ToListAsync();
        var facturas = await db.Facturas.AsNoTracking().Where(f => !f.Anulada && f.SaldoPendiente > 0).OrderBy(f => f.FechaVencimiento).ToListAsync();
        var activos = await db.Clientes.AsNoTracking().Where(c => c.Activo).Select(c => c.Id).ToListAsync();
        var filas = new List<ServicioSuspension>();
        foreach (var c in contratos)
        {
            var solicitud = solicitudes.FirstOrDefault(s => s.ContratoId == c.Id && s.FechaCancelacionUtc == null);
            if (solicitud == null && (c.EstadoRegistro != "Activo" || !activos.Contains(c.ClienteId))) continue;
            var deuda = facturas.Where(f => f.ContratoId == c.Id).ToList();
            var vencidas = deuda.Where(f => f.FechaVencimiento < hoy && hoy.DayNumber - f.FechaVencimiento.DayNumber > c.DiasGracia).ToList();
            filas.Add(new(c.Id, c.ClienteId, c.NumeroContrato, c.ClienteNombres + " " + c.ClienteApellidos, c.ClienteDocumento, c.ClienteTelefono, deuda.FirstOrDefault()?.ZonaServidor ?? "Sin verificar", deuda.Sum(f => f.SaldoPendiente), vencidas.Count, vencidas.Sum(f => f.SaldoPendiente), deuda.FirstOrDefault()?.Id, solicitud));
        }
        ViewBag.Historial = solicitudes;
        return View(filas);
    }
    // 2. SOLICITUD MANUAL SIN EJECUCIÓN DE RED
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Suspender(int servicioId, string motivo, string? observaciones)
    {
        observaciones = (observaciones ?? "").Trim();
        if (!ModelState.IsValid || observaciones.Length > 500 || motivo is not ("Falta de pago" or "Solicitud del cliente" or "Incumplimiento del contrato" or "Mantenimiento" or "Otro") || (motivo == "Otro" && observaciones.Length == 0)) return Error("Revise el motivo y las observaciones.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var c = await db.Contratos.SingleOrDefaultAsync(c => c.Id == servicioId && c.EstadoRegistro == "Activo");
        if (c == null || !await db.Clientes.AnyAsync(x => x.Id == c.ClienteId && x.Activo)) return Error("Contrato no disponible.");
        if (await db.SuspensionesServicio.AnyAsync(s => s.ContratoId == servicioId && s.FechaCancelacionUtc == null)) return Error("Ya existe una solicitud pendiente.");
        if (motivo == "Falta de pago")
        {
            var hoy = FechaNetix.Hoy;
            var fechas = await db.Facturas.Where(f => f.ContratoId == servicioId && !f.Anulada && f.SaldoPendiente > 0).Select(f => f.FechaVencimiento).ToListAsync();
            if (!fechas.Any(f => f < hoy && hoy.DayNumber - f.DayNumber > c.DiasGracia)) return Error("No hay deuda vencida fuera del plazo de gracia.");
        }
        db.SuspensionesServicio.Add(new() { ContratoId = servicioId, Motivo = motivo, Observaciones = observaciones, Usuario = User.Identity!.Name! });
        try { await db.SaveChangesAsync(); await tx.CommitAsync(); }
        catch (DbUpdateException) { return Error("No se confirmó la solicitud. Consulte el listado."); }
        TempData["Mensaje"] = "Solicitud registrada. No se ha ejecutado ningún corte.";
        return RedirectToAction(nameof(Index));
    }
    // 3. CANCELACIÓN DE SOLICITUD NO EJECUTADA
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancelar(int id)
    {
        var s = await db.SuspensionesServicio.SingleOrDefaultAsync(x => x.Id == id && x.FechaCancelacionUtc == null);
        if (s == null || s.FechaIntentoCorteUtc != null) return Error("No se puede cancelar una solicitud con intento de corte.");
        s.FechaCancelacionUtc = DateTime.UtcNow;
        s.UsuarioCancelacion = User.Identity!.Name!;
        try { await db.SaveChangesAsync(); } catch (DbUpdateException) { return Error("No se confirmó la cancelación."); }
        TempData["Mensaje"] = "Solicitud cancelada. No se realizó una reactivación de red.";
        return RedirectToAction(nameof(Index));
    }
    // 4. EJECUCIÓN Y CONFIRMACIÓN DE RED
    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> EjecutarCorte(int id) => CambiarRed(id, false);

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Reactivar(int id) => CambiarRed(id, true);

    private async Task<IActionResult> CambiarRed(int id, bool reactivar)
    {
        try
        {
            // Persistir la intención antes de cualquier escritura en el router.
            await using (var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable))
            {
                var s = await db.SuspensionesServicio.SingleOrDefaultAsync(x => x.Id == id && x.FechaCancelacionUtc == null);
                if (s == null || (reactivar ? s.FechaCorteConfirmadoUtc == null : s.FechaCorteConfirmadoUtc != null)) return Error("Operación no disponible.");
                var c = await db.Contratos.SingleAsync(x => x.Id == s.ContratoId);
                if (c.EstadoRegistro != "Activo" || !await db.Clientes.AnyAsync(x => x.Id == c.ClienteId && x.Activo)) return Error("Contrato o cliente inactivo.");
                if (await db.Contratos.CountAsync(x => x.ClienteId == c.ClienteId && x.EstadoRegistro == "Activo") != 1) return Error("El cliente debe tener un único contrato activo.");
                var conexiones = await db.ConexionesClientes.Where(x => x.ClienteId == c.ClienteId && x.Activa).ToListAsync();
                if (conexiones.Count != 1 || conexiones[0].PlanInternetId != c.PlanInternetId) return Error("Conexión no identificada de forma inequívoca.");
                var cn = conexiones[0];
                if (await db.ConexionesClientes.CountAsync(x => x.MikroTikId == cn.MikroTikId && x.SecretPppoe == cn.SecretPppoe) != 1) return Error("Usuario PPPoE duplicado.");
                var router = await db.MikroTiks.SingleAsync(x => x.Id == cn.MikroTikId);
                if (!router.Activo || !router.ControlPPPoE || string.IsNullOrEmpty(router.PasswordApiProtegida)) return Error("Router no disponible.");
                var clave = proteccion.CreateProtector("Netix.MikroTik.PasswordApi.v1").Unprotect(router.PasswordApiProtegida);
                var usuarios = await api.ConsultarUsuariosPPPoEAsync(router.DireccionIP, router.PuertoAPI, router.Usuario, clave, router.UsarApiSSL);
                var coincidencias = usuarios.Where(x => x.Nombre == cn.SecretPppoe && x.Servicio == "pppoe").ToList();
                if (coincidencias.Count != 1 || string.IsNullOrWhiteSpace(cn.RemoteAddressPppoe) || coincidencias[0].IPConfigurada != cn.RemoteAddressPppoe) return Error("Usuario o IP no coincide con el router.");
                if (s.FechaIntentoCorteUtc == null)
                {
                    if (coincidencias[0].Deshabilitado) return Error("El usuario ya estaba deshabilitado fuera de esta solicitud.");
                    s.ConexionCorteId = cn.Id; s.RouterCorteId = cn.MikroTikId; s.UsuarioPppoeCorte = cn.SecretPppoe;
                }
                if (s.ConexionCorteId != cn.Id || s.RouterCorteId != cn.MikroTikId || s.UsuarioPppoeCorte != cn.SecretPppoe) return Error("La identidad de la conexión cambió.");
                if (s.Motivo == "Falta de pago")
                {
                    var hoy = FechaNetix.Hoy;
                    var fechas = await db.Facturas.Where(x => x.ContratoId == c.Id && !x.Anulada && x.SaldoPendiente > 0).Select(x => x.FechaVencimiento).ToListAsync();
                    bool mora = fechas.Any(x => x < hoy && hoy.DayNumber - x.DayNumber > c.DiasGracia);
                    if (reactivar && mora || !reactivar && !mora && s.FechaIntentoCorteUtc == null) return Error("La deuda actual no permite esta operación.");
                }
                if (reactivar) s.FechaIntentoReactivacionUtc ??= DateTime.UtcNow;
                else s.FechaIntentoCorteUtc ??= DateTime.UtcNow;
                await db.SaveChangesAsync(); await tx.CommitAsync();
            }
            await using var ejecucion = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            db.ChangeTracker.Clear();
            var registro = await db.SuspensionesServicio.SingleAsync(x => x.Id == id);
            if (registro.FechaCancelacionUtc != null || (reactivar ? registro.FechaCorteConfirmadoUtc == null : registro.FechaCorteConfirmadoUtc != null)) return Error("Operación ya procesada.");
            var conexion = await db.ConexionesClientes.SingleAsync(x => x.Id == registro.ConexionCorteId);
            var contrato = await db.Contratos.SingleAsync(x => x.Id == registro.ContratoId);
            if (!conexion.Activa || conexion.ClienteId != contrato.ClienteId || conexion.MikroTikId != registro.RouterCorteId || conexion.SecretPppoe != registro.UsuarioPppoeCorte || contrato.EstadoRegistro != "Activo") return Error("La conexión cambió.");
            if (reactivar && registro.Motivo == "Falta de pago")
            {
                var hoy = FechaNetix.Hoy;
                var fechas = await db.Facturas.Where(x => x.ContratoId == contrato.Id && !x.Anulada && x.SaldoPendiente > 0).Select(x => x.FechaVencimiento).ToListAsync();
                if (fechas.Any(x => x < hoy && hoy.DayNumber - x.DayNumber > contrato.DiasGracia)) return Error("Todavía hay deuda vencida.");
            }
            var equipo = await db.MikroTiks.SingleAsync(x => x.Id == conexion.MikroTikId);
            if (!equipo.Activo || !equipo.ControlPPPoE || string.IsNullOrEmpty(equipo.PasswordApiProtegida)) return Error("Router no disponible.");
            var password = proteccion.CreateProtector("Netix.MikroTik.PasswordApi.v1").Unprotect(equipo.PasswordApiProtegida);
            await api.AdministrarPPPoEAsync(equipo.DireccionIP, equipo.PuertoAPI, equipo.Usuario, password, equipo.UsarApiSSL, conexion.SecretPppoe, reactivar ? "Reactivar" : "Suspender");
            if (reactivar)
            {
                registro.FechaReactivacionConfirmadaUtc = DateTime.UtcNow;
                registro.UsuarioReactivacion = User.Identity!.Name!;

                // Cerrar el registro para permitir una futura suspensión.
                registro.FechaCancelacionUtc = DateTime.UtcNow;
            }
            else registro.FechaCorteConfirmadoUtc = DateTime.UtcNow;
            await db.SaveChangesAsync(); await ejecucion.CommitAsync();
            TempData["Mensaje"] = reactivar ? "Usuario habilitado en MikroTik. No implica sesión conectada." : "Corte confirmado en MikroTik.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception) { return Error("Operación no confirmada. Revise el inventario PPPoE antes de reintentar la misma operación."); }
    }
    private IActionResult Error(string mensaje) { TempData["Error"] = mensaje; return RedirectToAction(nameof(Index)); }
}
public sealed record ServicioSuspension(int Id, int ClienteId, string Codigo, string Cliente, string Documento, string Telefono, string Zona, decimal Saldo, int Vencidas, decimal SaldoVencido, int? FacturaId, SuspensionServicio? Solicitud);
