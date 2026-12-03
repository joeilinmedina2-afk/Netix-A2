using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Netix.Models;

public class Pago
{
    public int Id { get; set; }
    public int FacturaId { get; set; }
    public Guid OperacionId { get; set; }
    [Precision(18, 2)]
    public decimal Monto { get; set; }
    public DateOnly FechaPago { get; set; }
    public DateTime FechaRegistroUtc { get; set; }
    [Required, StringLength(30)]
    public string FormaPago { get; set; } = "";
    [StringLength(150)]
    public string ReferenciaPago { get; set; } = "";
    [Required, StringLength(50)]
    public string UsuarioRegistro { get; set; } = "";
    public bool Anulado { get; set; }
    public DateTime? FechaAnulacionUtc { get; set; }
    [StringLength(500)]
    public string MotivoAnulacion { get; set; } = "";
    [StringLength(50)]
    public string UsuarioAnulacion { get; set; } = "";
    [Timestamp]
    public byte[] Version { get; set; } = null!;
    [NotMapped]
    public string NumeroRecibo => $"REC-{Id:D8}";
}
