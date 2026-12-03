using System;

namespace Netix.Services;

public static class ImpuestosNetix
{
    public const decimal TasaItbis = 0.18m;
    public const decimal TasaCdt = 0.02m;
    public const decimal TasaIsc = 0.10m;

    // DESGLOSE DE IMPUESTOS INCLUIDOS
    public static DesgloseInternet Calcular(decimal precioFinal,
        bool aplicaItbis, bool aplicaCdt, bool aplicaIsc)
    {
        if (precioFinal < 0 || Redondear(precioFinal) != precioFinal)
            throw new ArgumentOutOfRangeException(nameof(precioFinal));

        decimal ti = aplicaItbis ? TasaItbis : 0m;
        decimal tc = aplicaCdt ? TasaCdt : 0m;
        decimal ts = aplicaIsc ? TasaIsc : 0m;
        decimal subtotal = Redondear(precioFinal / (1m + ti + tc + ts));
        decimal itbis = Redondear(subtotal * ti);
        decimal cdt = Redondear(subtotal * tc);
        decimal isc = Redondear(subtotal * ts);
        return new DesgloseInternet(subtotal, itbis, cdt, isc,
            precioFinal - (subtotal + itbis + cdt + isc));
    }

    private static decimal Redondear(decimal valor) =>
        decimal.Round(valor, 2, MidpointRounding.AwayFromZero);
}

public sealed record DesgloseInternet(decimal Subtotal, decimal Itbis,
    decimal Cdt, decimal Isc, decimal AjusteRedondeo)
{
    public decimal TotalImpuestos => Itbis + Cdt + Isc;
    public decimal Total => Subtotal + TotalImpuestos + AjusteRedondeo;
}
