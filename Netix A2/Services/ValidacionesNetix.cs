using System.Text.RegularExpressions;
namespace Netix.Services;
public static class ValidacionesNetix
{
    // 01. NORMALIZAR SIN CAMBIAR LOS DATOS REGISTRADOS.
    public static string Normalizar(string? valor) => (valor ?? "").Trim().Replace("-", "").Replace(" ", "");
    // 02. VALIDAR FORMATO, NO AUTENTICIDAD NI DIGITO VERIFICADOR.
    public static bool Cedula(string? valor) => Regex.IsMatch((valor ?? "").Trim(), @"\A(?:[0-9]{11}|[0-9]{3}-[0-9]{7}-[0-9])\z");
    public static bool Rnc(string? valor) => Cedula(valor) || Regex.IsMatch((valor ?? "").Trim(), @"\A(?:[0-9]{9}|[0-9]-[0-9]{2}-[0-9]{5}-[0-9])\z");
    public static bool TelefonoDominicano(string? valor) => Regex.IsMatch((valor ?? "").Trim(), @"\A(?:[0-9]{10}|[0-9]{3}-[0-9]{3}-[0-9]{4})\z");
}
