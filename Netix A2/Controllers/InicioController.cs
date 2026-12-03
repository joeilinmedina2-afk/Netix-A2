using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Netix.Data;

namespace Netix.Controllers
{
    [Authorize(Roles = "Administrador,Secretaria")]
    public class InicioController : Controller
    {
        private readonly NetixDbContext _context;

        public InicioController(NetixDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var hoy = DateOnly.FromDateTime(
                DateTime.UtcNow.AddHours(-4));

            var inicioMes = new DateOnly(
                hoy.Year, hoy.Month, 1);

            var siguienteMes = inicioMes.AddMonths(1);

            // 1. CLIENTES
            ViewBag.ClientesRegistrados =
                await _context.Clientes.CountAsync();

            ViewBag.ClientesActivos =
                await _context.Clientes.CountAsync(
                    c => c.Activo);

            // 2. CONTRATOS ACTIVOS
            ViewBag.ServiciosActivos =
                await _context.Contratos.CountAsync(c =>
                    c.EstadoRegistro == "Activo" &&
                    c.FechaActivacion != null &&
                    c.FechaActivacion <= hoy &&
                    c.FechaInicioVigencia != null &&
                    c.FechaInicioVigencia <= hoy &&
                    (c.FechaVencimiento == null ||
                     c.FechaVencimiento >= hoy));

            // 3. FACTURACIÓN
            var pendientes = _context.Facturas
                .Where(f => !f.Anulada &&
                            f.SaldoPendiente > 0);

            ViewBag.FacturasPendientes =
                await pendientes.CountAsync();

            ViewBag.FacturasVencidas =
                await pendientes.CountAsync(
                    f => f.FechaVencimiento < hoy);

            ViewBag.SaldoPendiente =
                await pendientes.SumAsync(
                    f => (decimal?)f.SaldoPendiente) ?? 0m;

            // 4. PAGOS DEL MES
            var pagosMes = _context.Pagos.Where(p =>
                !p.Anulado &&
                p.FechaPago >= inicioMes &&
                p.FechaPago < siguienteMes);

            ViewBag.PagosMes =
                await pagosMes.CountAsync();

            // 5. SOPORTE TÉCNICO
            ViewBag.TicketsPendientes =
                await _context.SolicitudesSoporte.CountAsync(s =>
                    s.EstadoTicket != "Resuelto" &&
                    s.EstadoTicket != "Cerrado");

            // 6. INDICADORES ADMINISTRATIVOS
            if (User.IsInRole("Administrador"))
            {
                ViewBag.SuspensionesRegistradas =
                    await _context.SuspensionesServicio
                        .CountAsync(s =>
                            s.FechaCancelacionUtc == null);

                ViewBag.IngresosMes =
                    await pagosMes.SumAsync(
                        p => (decimal?)p.Monto) ?? 0m;
            }

            return View();
        }
    }
}