using System.ComponentModel.DataAnnotations;
namespace Netix.Models;
public class ConfiguracionNotificacion
{
    public int Id { get; set; }
    [StringLength(20)] public string Canal { get; set; } = "";
    [StringLength(250)] public string Proveedor { get; set; } = "";
    [StringLength(250)] public string Usuario { get; set; } = "";
    [StringLength(250)] public string Remitente { get; set; } = "";
    public int? Puerto { get; set; }
    public string CredencialProtegida { get; set; } = "";
    public DateTime FechaActualizacionUtc { get; set; }
    [Timestamp] public byte[] Version { get; set; } = null!;
}
