using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace Netix.Models;
public class SolicitudSoporte
{
    public int Id { get; set; }
    public int ClienteId { get; set; }
    public int ServicioId { get; set; }
    public Guid OperacionId { get; set; }
    [NotMapped] public string NumeroTicket => $"SOP-{Id:D8}";
    public DateTime FechaHoraReporte { get; set; }
    [StringLength(50)] public string EmpleadoRegistro { get; set; } = "";
    [Timestamp] public byte[]? Version { get; set; } = null!;
    [StringLength(30)] public string? CanalRecepcion { get; set; }
    [StringLength(80)] public string? TipoAveria { get; set; }
    [StringLength(40)] public string? EquipoAfectado { get; set; }
    [StringLength(20)] public string? Prioridad { get; set; }
    [StringLength(4000)] public string? DescripcionProblema { get; set; }
    [StringLength(40)] public string? EstadoTicket { get; set; }
    [StringLength(100)] public string? TecnicoAsignado { get; set; }
    [StringLength(4000)] public string? DiagnosticoTecnico { get; set; }
    [StringLength(4000)] public string? SolucionAplicada { get; set; }
    [StringLength(4000)] public string? Observaciones { get; set; }
    [StringLength(10)] public string? ConformidadCliente { get; set; }
    public DateTime? FechaInicioFalla { get; set; }
    public DateTime? FechaAsignacion { get; set; }
    public DateTime? FechaVisita { get; set; }
    public DateTime? FechaResolucion { get; set; }
    public DateTime? FechaCierre { get; set; }
}
