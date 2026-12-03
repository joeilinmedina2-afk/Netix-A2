using Microsoft.EntityFrameworkCore;
using Netix.Data;

namespace Netix.Services;

// Evaluación de solo lectura. No modifica SQL Server ni MikroTik.
public sealed class EvaluadorMoraNetixService(NetixDbContext db)
{
    public sealed record ContratoEnMora(int ContratoId, string NumeroContrato, int FacturasVencidas, decimal SaldoVencido);

    public async Task<IReadOnlyList<ContratoEnMora>> ObtenerCandidatosSuspensionAsync(CancellationToken ct = default)
    {
        var hoy = FechaNetix.Hoy;
        var contratos = await db.Contratos.AsNoTracking()
            .Where(c => c.EstadoRegistro == "Activo" &&
                        db.Clientes.Any(cliente => cliente.Id == c.ClienteId && cliente.Activo) &&
                        !db.SuspensionesServicio.Any(s => s.ContratoId == c.Id && s.FechaCancelacionUtc == null))
            .Select(c => new { c.Id, c.NumeroContrato, c.DiasGracia })
            .ToListAsync(ct);

        var ids = contratos.Select(c => c.Id).ToArray();
        var pendientes = await db.Facturas.AsNoTracking()
            .Where(f => ids.Contains(f.ContratoId) && !f.Anulada && f.SaldoPendiente > 0)
            .Select(f => new { f.ContratoId, f.FechaVencimiento, f.SaldoPendiente })
            .ToListAsync(ct);

        return contratos.Select(c =>
        {
            var vencidas = pendientes.Where(f => f.ContratoId == c.Id &&
                f.FechaVencimiento < hoy && hoy.DayNumber - f.FechaVencimiento.DayNumber > c.DiasGracia).ToList();
            return new ContratoEnMora(c.Id, c.NumeroContrato, vencidas.Count, vencidas.Sum(f => f.SaldoPendiente));
        }).Where(x => x.FacturasVencidas > 0).ToList();
    }
}
