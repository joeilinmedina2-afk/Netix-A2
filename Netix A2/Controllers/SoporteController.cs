using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Netix.Data;
using Netix.Models;
namespace Netix.Controllers;
[Authorize(Roles = "Administrador,Secretaria")]
public class SoporteController(NetixDbContext db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        ViewBag.Clientes = await db.Clientes.AsNoTracking().Select(c => new { id = c.Id, nombre = c.Nombres + " " + c.Apellidos, telefono = c.Telefono, sector = c.BarrioLocalidadDepartamento, direccion = c.Direccion }).ToListAsync();
        ViewBag.Contratos = await db.Contratos.AsNoTracking().Select(c => new { id = c.Id, clienteId = c.ClienteId, plan = c.PlanNombre, velocidad = c.VelocidadDescarga + " / " + c.VelocidadSubida }).ToListAsync();
        return View(await db.SolicitudesSoporte.AsNoTracking().OrderByDescending(x => x.Id).ToListAsync());
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Guardar([Bind("Id,ClienteId,ServicioId,OperacionId,CanalRecepcion,TipoAveria,EquipoAfectado,Prioridad,DescripcionProblema,EstadoTicket,TecnicoAsignado,DiagnosticoTecnico,SolucionAplicada,Observaciones,ConformidadCliente,FechaInicioFalla,FechaAsignacion,FechaVisita,FechaResolucion,FechaCierre")] SolicitudSoporte entrada, string? versionTexto)
    {
        if (!ModelState.IsValid || entrada.OperacionId == Guid.Empty || string.IsNullOrWhiteSpace(entrada.DescripcionProblema) || entrada.CanalRecepcion is not ("Llamada" or "WhatsApp" or "Presencial" or "App/Web") || entrada.TipoAveria is not ("Lentitud" or "Sin conexión" or "Intermitencia" or "Cortes frecuentes" or "Daño físico de cable/equipo" or "Otro") || entrada.Prioridad is not ("Baja" or "Media" or "Alta" or "Crítica") || entrada.EstadoTicket is not ("Abierto" or "Asignado" or "En proceso" or "En espera del cliente" or "Resuelto" or "Cerrado") || !await db.Contratos.AnyAsync(c => c.Id == entrada.ServicioId && c.ClienteId == entrada.ClienteId)) return Error("Revise el cliente, contrato y datos obligatorios.");
        if (entrada.EstadoTicket is "Resuelto" or "Cerrado" && string.IsNullOrWhiteSpace(entrada.SolucionAplicada)) return Error("Indique la solución aplicada.");
        if (entrada.EstadoTicket == "Cerrado" && entrada.FechaCierre == null) return Error("Indique la fecha de cierre.");
        if (entrada.EstadoTicket is "Asignado" or "En proceso" && string.IsNullOrWhiteSpace(entrada.TecnicoAsignado))
            return Error("Indique el técnico asignado antes de cambiar el estado.");
        if (entrada.EstadoTicket == "Cerrado" && entrada.FechaResolucion == null)
            return Error("Registre la fecha de resolución antes de cerrar el ticket.");
        if (entrada.FechaInicioFalla.HasValue && entrada.FechaResolucion.HasValue && entrada.FechaResolucion < entrada.FechaInicioFalla)
            return Error("La resolución no puede ser anterior al inicio de la avería.");
        if (entrada.FechaResolucion.HasValue && entrada.FechaCierre.HasValue && entrada.FechaCierre < entrada.FechaResolucion)
            return Error("El cierre no puede ser anterior a la resolución.");
        if (!string.IsNullOrWhiteSpace(entrada.TecnicoAsignado) && entrada.FechaAsignacion == null)
            entrada.FechaAsignacion = DateTime.UtcNow.AddHours(-4);
        if (entrada.EstadoTicket == "Resuelto" && entrada.FechaResolucion == null)
            entrada.FechaResolucion = DateTime.UtcNow.AddHours(-4);
        if (entrada.Id == 0)
        {
            if (await db.SolicitudesSoporte.AnyAsync(x => x.OperacionId == entrada.OperacionId)) return RedirectToAction(nameof(Index));
            entrada.FechaHoraReporte = DateTime.UtcNow.AddHours(-4);
            entrada.EmpleadoRegistro = User.Identity!.Name!;
            db.SolicitudesSoporte.Add(entrada);
        }
        else
        {
            var actual = await db.SolicitudesSoporte.FindAsync(entrada.Id);
            if (actual == null || Convert.ToBase64String(actual.Version!) != versionTexto || actual.ClienteId != entrada.ClienteId || actual.ServicioId != entrada.ServicioId) return Error("La solicitud cambió o el contrato no coincide. Vuelva a abrirla.");
            actual.Prioridad = entrada.Prioridad;
            actual.ConformidadCliente = entrada.ConformidadCliente;
            actual.DescripcionProblema = entrada.DescripcionProblema;
            actual.FechaResolucion = entrada.FechaResolucion;
            actual.EquipoAfectado = entrada.EquipoAfectado;
            actual.EstadoTicket = entrada.EstadoTicket;
            actual.TipoAveria = entrada.TipoAveria;
            actual.FechaCierre = entrada.FechaCierre;
            actual.CanalRecepcion = entrada.CanalRecepcion;
            actual.DiagnosticoTecnico = entrada.DiagnosticoTecnico;
            actual.TecnicoAsignado = entrada.TecnicoAsignado;
            actual.FechaAsignacion = entrada.FechaAsignacion;
            actual.FechaInicioFalla = entrada.FechaInicioFalla;
            actual.Observaciones = entrada.Observaciones;
            actual.SolucionAplicada = entrada.SolucionAplicada;
            actual.FechaVisita = entrada.FechaVisita;
        }
        try { await db.SaveChangesAsync(); TempData["MensajeSoporte"] = "Solicitud guardada correctamente."; }
        catch (DbUpdateException) { return Error("No se confirmó el guardado. Consulte el listado antes de repetirlo."); }
        return RedirectToAction(nameof(Index));
    }
    private IActionResult Error(string mensaje) { TempData["ErrorSoporte"] = mensaje; return RedirectToAction(nameof(Index)); }
}
