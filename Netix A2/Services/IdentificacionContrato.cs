using System.Text.RegularExpressions;
namespace Netix.Services;
public static class IdentificacionContrato
{
    // 01. VALIDAR IDENTIFICACION SIN ALTERAR EL REGISTRO DEL CLIENTE
    public static string? Error(string? tipo, string? numero)
    {
        if (string.IsNullOrWhiteSpace(tipo) || string.IsNullOrWhiteSpace(numero))
            return "Complete el tipo y número de identificación en Clientes.";
        var t = tipo.Trim().ToUpperInvariant();
        var n = numero.Trim();
        if (t is "CEDULA" or "CÉDULA")
            return ValidacionesNetix.Cedula(n) ? null : "La cédula no supera la validación de sus 11 dígitos. Verifique el documento en Clientes.";
        if (t == "RNC")
            return ValidacionesNetix.Normalizar(n).Length == 9 && ValidacionesNetix.Rnc(n) ? null : "Verifique el RNC del cliente.";
        if (t is "PASAPORTE" or "RESIDENCIA" or "OTRO")
            return Regex.IsMatch(n, @"\A[A-Za-z0-9][A-Za-z0-9-]{0,19}\z") ? null : "Verifique el número de identificación del cliente.";
        return "Seleccione un tipo de identificación válido en Clientes.";
    }
}
