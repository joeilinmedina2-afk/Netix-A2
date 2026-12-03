using System.ComponentModel.DataAnnotations;
namespace Netix.Models;
public class SuspensionServicio
{
    public int Id { get; set; }
    public int ContratoId { get; set; }
    [StringLength(100)] public string Motivo { get; set; } = "";
    [StringLength(500)] public string Observaciones { get; set; } = "";
    [StringLength(50)] public string Usuario { get; set; } = "";
    public DateTime FechaSolicitudUtc { get; set; } = DateTime.UtcNow;
    public DateTime? FechaCancelacionUtc { get; set; }
    [StringLength(50)] public string UsuarioCancelacion { get; set; } = "";
    public int? ConexionCorteId { get; set; }
    public int? RouterCorteId { get; set; }
    [StringLength(100)] public string? UsuarioPppoeCorte { get; set; }
    public DateTime? FechaIntentoCorteUtc { get; set; }
    public DateTime? FechaCorteConfirmadoUtc { get; set; }
    public DateTime? FechaIntentoReactivacionUtc { get; set; }
    public DateTime? FechaReactivacionConfirmadaUtc { get; set; }
    [StringLength(50)] public string? UsuarioReactivacion { get; set; }
    [Timestamp] public byte[] Version { get; set; } = null!;
}
