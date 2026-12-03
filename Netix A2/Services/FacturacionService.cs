using Microsoft.EntityFrameworkCore;
using Netix.Data;
using Netix.Models;
using System.Data;

namespace Netix.Services;

public class FacturacionService(NetixDbContext db)
{
    // GENERACIÓN COMPARTIDA
    public async Task<(Factura? Factura, string Error)> GenerarAsync(int contratoId, string usuario, bool automatico = false, CancellationToken ct = default, DateOnly? periodoSolicitado = null, bool vistaPrevia = false, string? zonaSolicitada = null, decimal? totalEsperado = null)
    {
        var hoy = FechaNetix.Hoy;
        var mes = new DateOnly(hoy.Year, hoy.Month, 1);
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var c = await db.Contratos.SingleOrDefaultAsync(x => x.Id == contratoId);
        if (c == null || c.EstadoRegistro != "Activo" || c.FechaActivacion == null || c.FechaActivacion > hoy || c.FechaInicioVigencia == null || c.FechaInicioVigencia > hoy || (c.FechaVencimiento.HasValue && c.FechaVencimiento.Value < hoy) || c.DiaPago < 1 || c.DiaPago > 31 || c.Mensualidad <= 0 || decimal.Round(c.Mensualidad, 2) != c.Mensualidad)
            return (null, "El contrato no reúne las condiciones para facturar.");
        var config = await db.FacturacionesClientes.AsNoTracking().SingleOrDefaultAsync(x => x.ClienteId == c.ClienteId, ct);
        var anticipado = config?.TipoFacturacion == "Prepago" && config.PeriodoFacturacion == "MesSiguiente";
        var periodo = periodoSolicitado ?? (anticipado ? mes.AddMonths(1) : mes);
        if (periodo != mes && (!anticipado || periodo != mes.AddMonths(1)))
            return (null, "Período no permitido para la configuración del cliente.");
        if (automatico && periodo != (anticipado ? mes.AddMonths(1) : mes))
            return (null, "Período automático no válido.");
        if (c.FechaVencimiento.HasValue && c.FechaVencimiento.Value < periodo)
            return (null, "El contrato vence antes del período solicitado.");
        if (periodo > mes && !await db.Facturas.AnyAsync(x => x.ContratoId == c.Id && x.Periodo == mes && !x.Anulada, ct))
            return (null, "Revise primero la mensualidad del mes en curso; no se anticipará una factura si falta ese período.");
        if (await db.Facturas.AnyAsync(f => f.ContratoId == contratoId && f.Periodo == periodo))
            return (null, "Ya existe una factura para este contrato y período.");
        if (string.IsNullOrWhiteSpace(c.EmpresaRnc) || string.IsNullOrWhiteSpace(c.EmpresaNombre))
            return (null, "El contrato no contiene los datos de la empresa.");
        if (!await db.Clientes.AnyAsync(x => x.Id == c.ClienteId && x.Activo, ct))
            return (null, "El cliente no está activo.");
        if (automatico && !await Programado(c, hoy, ct))
            return (null, "Facturación automática no programada para este momento.");
        var conceptos = await db.ConceptosFactura.Where(x => x.ContratoId == c.Id && x.FacturaId == null && !x.Cancelado).ToListAsync(ct);
        var nuevos = new List<ConceptoFactura> { new() { ContratoId = c.Id, Tipo = "Mensualidad", Descripcion = c.PlanNombre, Importe = c.Mensualidad, Usuario = usuario } };
        if (!await db.Facturas.AnyAsync(x => x.ContratoId == c.Id, ct) && c.CostoInstalacion > 0)
            nuevos.Add(new() { ContratoId = c.Id, Tipo = "Instalacion", Descripcion = "Instalación", Importe = c.CostoInstalacion, Usuario = usuario });
        var total = conceptos.Sum(x => x.Importe) + nuevos.Sum(x => x.Importe);
        if (total < 0 || total > 9999999999999999.99m)
            return (null, "Revise los cargos y descuentos pendientes: total fuera de rango.");
        var d = ImpuestosNetix.Calcular(total, c.AplicaItbis, c.AplicaCdt, c.AplicaIsc);
        var diaPago = config?.DiaPago ?? c.DiaPago;
        if (diaPago < 1 || diaPago > 31) return (null, "Día de pago no válido.");
        var vence = periodo.AddDays(Math.Min(diaPago, DateTime.DaysInMonth(periodo.Year, periodo.Month)) - 1);
        var zonas = await db.ConexionesClientes.AsNoTracking().Where(x => x.ClienteId == c.ClienteId && x.PlanInternetId == c.PlanInternetId && x.Activa).Select(x => x.MikroTik.Nombre).Distinct().ToListAsync(ct);
        if (vence < hoy) vence = hoy;
        var f = new Factura
        {
            ContratoId = c.Id,
            Periodo = periodo,
            FechaEmision = hoy,
            FechaVencimiento = vence,
            CodigoServicio = c.NumeroContrato,
            ZonaServidor = zonas.Count == 1 ? zonas[0] : "Sin asignar",
            Subtotal = d.Subtotal,
            Itbis = d.Itbis,
            Cdt = d.Cdt,
            Isc = d.Isc,
            AjusteRedondeo = d.AjusteRedondeo,
            Total = d.Total,
            SaldoPendiente = d.Total,
            AplicaItbis = c.AplicaItbis,
            AplicaCdt = c.AplicaCdt,
            AplicaIsc = c.AplicaIsc,
            TasaItbis = c.AplicaItbis ? ImpuestosNetix.TasaItbis * 100 : 0,
            TasaCdt = c.AplicaCdt ? ImpuestosNetix.TasaCdt * 100 : 0,
            TasaIsc = c.AplicaIsc ? ImpuestosNetix.TasaIsc * 100 : 0,
            UsuarioEmision = usuario
            ,
            EmpresaNombre = c.EmpresaNombre
            ,
            EmpresaRazonSocial = c.EmpresaRazonSocial
            ,
            EmpresaRnc = c.EmpresaRnc
            ,
            EmpresaDireccion = c.EmpresaDireccion
            ,
            EmpresaTelefono = c.EmpresaTelefono
            ,
            EmpresaCorreo = c.EmpresaCorreo
            ,
            ClienteNombres = c.ClienteNombres
            ,
            ClienteApellidos = c.ClienteApellidos
            ,
            ClienteTipoDocumento = c.ClienteTipoDocumento
            ,
            ClienteDocumento = c.ClienteDocumento
            ,
            ClienteDireccion = c.ClienteDireccion
            ,
            ClienteTelefono = c.ClienteTelefono
            ,
            ClienteCorreo = c.ClienteCorreo
            ,
            PlanNombre = c.PlanNombre
        };
        if (!string.IsNullOrEmpty(zonaSolicitada) && f.ZonaServidor != zonaSolicitada)
            return (null, "El contrato no pertenece a la zona seleccionada.");
        if (totalEsperado.HasValue && totalEsperado.Value != f.Total)
            return (null, "El importe cambió desde la vista previa.");
        if (vistaPrevia) return (f, "");
        db.Facturas.Add(f);
        foreach (var concepto in conceptos) concepto.Factura = f;
        foreach (var concepto in nuevos) { concepto.Factura = f; db.ConceptosFactura.Add(concepto); }
        try { await db.SaveChangesAsync(ct); await tx.CommitAsync(); }
        catch (DbUpdateException) { db.ChangeTracker.Clear(); return (null, "No se pudo guardar la factura. Consulte el listado antes de reintentar."); }
        return (f, "");
    }

    // PROGRAMACIÓN INDIVIDUAL
    private async Task<bool> Programado(Contrato c, DateOnly hoy, CancellationToken ct)
    {
        var config = await db.FacturacionesClientes.AsNoTracking().SingleOrDefaultAsync(x => x.ClienteId == c.ClienteId, ct);
        var conexiones = await db.ConexionesClientes.AsNoTracking().Where(x => x.ClienteId == c.ClienteId && x.PlanInternetId == c.PlanInternetId && x.Activa).Select(x => x.MikroTik).ToListAsync(ct);
        if (conexiones.Count != 1 || !conexiones[0].Activo) return false;
        var router = conexiones[0];
        if (config?.FacturacionAutomatica != true) return false;
        // No anticipar ni interpretar automáticamente ciclos de pospago.
        if ((config?.TipoFacturacion ?? router.TipoFacturacion) != "Prepago") return false;
        int dia = config?.DiaFacturacion ?? router.DiaGeneracionFactura;
        var hora = config?.HoraFacturacion ?? TimeSpan.Zero;
        if (dia < 1 || dia > 31 || hora < TimeSpan.Zero || hora >= TimeSpan.FromDays(1)) return false;
        var fecha = new DateOnly(hoy.Year, hoy.Month, Math.Min(dia, DateTime.DaysInMonth(hoy.Year, hoy.Month)));
        return hoy > fecha || (hoy == fecha && DateTime.UtcNow.AddHours(-4).TimeOfDay >= hora);
    }
}
