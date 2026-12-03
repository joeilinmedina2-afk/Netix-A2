using Microsoft.EntityFrameworkCore;
using Netix.Data;

namespace Netix.Services;

public class FacturacionAutomaticaService(IServiceScopeFactory scopes, ILogger<FacturacionAutomaticaService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        do
        {
            try
            {
                using var scope = scopes.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<NetixDbContext>();
                var hoy = FechaNetix.Hoy;
                var periodo = new DateOnly(hoy.Year, hoy.Month, 1);
                var siguiente = periodo.AddMonths(1);
                var ids = await db.Contratos.AsNoTracking().Where(c => c.EstadoRegistro == "Activo" && c.FechaActivacion <= hoy && (c.FechaVencimiento == null || c.FechaVencimiento >= hoy) && !db.Facturas.Any(f => f.ContratoId == c.Id && f.Periodo == (db.FacturacionesClientes.Any(x => x.ClienteId == c.ClienteId && x.TipoFacturacion == "Prepago" && x.PeriodoFacturacion == "MesSiguiente") ? siguiente : periodo))).Select(c => c.Id).ToListAsync(ct);
                foreach (var id in ids)
                {
                    ct.ThrowIfCancellationRequested();
                    try
                    {
                        using var individual = scopes.CreateScope();
                        var servicio = individual.ServiceProvider.GetRequiredService<FacturacionService>();
                        var resultado = await servicio.GenerarAsync(id, "Sistema", true, ct);
                        if (resultado.Factura != null) logger.LogInformation("Factura automática {Id} registrada.", resultado.Factura.Id);
                    }
                    catch (Exception ex) when (!ct.IsCancellationRequested)
                    { logger.LogError(ex, "Error de facturación del contrato {Id}.", id); }
                }
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            { logger.LogError(ex, "Error en el ciclo de facturación automática."); }
        } while (await timer.WaitForNextTickAsync(ct));
    }
}
