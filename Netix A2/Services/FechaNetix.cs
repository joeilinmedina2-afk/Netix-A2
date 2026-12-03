using System;
namespace Netix.Services;
public static class FechaNetix
{
    public static DateTime Ahora => DateTime.UtcNow.AddHours(-4);
    public static DateOnly Hoy => DateOnly.FromDateTime(Ahora);
    public static bool InicioValido(DateOnly inicio) => inicio >= Hoy;
    public static DateOnly? Vencimiento(DateOnly inicio, int meses)
    {
        if (meses == 0) return null;
        if (meses != 6 && meses != 12 && meses != 24) throw new ArgumentOutOfRangeException(nameof(meses));
        return inicio.AddMonths(meses);
    }
}
