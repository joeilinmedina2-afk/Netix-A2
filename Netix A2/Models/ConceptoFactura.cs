using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
namespace Netix.Models;

public class ConceptoFactura
{
    public int Id { get; set; }
    public int ContratoId { get; set; }
    public int? FacturaId { get; set; }
    public Factura? Factura { get; set; }
    [StringLength(30)] public string Tipo { get; set; } = "";
    [StringLength(250)] public string Descripcion { get; set; } = "";
    [Precision(18, 2)] public decimal Importe { get; set; }
    public Guid OperacionId { get; set; } = Guid.NewGuid();
    public bool Cancelado { get; set; }
    public DateTime FechaUtc { get; set; } = DateTime.UtcNow;
    [StringLength(50)] public string Usuario { get; set; } = "";
    public DateTime? FechaCancelacionUtc { get; set; }
    [StringLength(50)] public string UsuarioCancelacion { get; set; } = "";
    [StringLength(500)] public string MotivoCancelacion { get; set; } = "";
}

