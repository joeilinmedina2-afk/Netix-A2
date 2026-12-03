using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Netix.Models;

[Index(nameof(ContratoId), nameof(Periodo), IsUnique = true)]
public class Factura
{
    public int Id { get; set; }
    public int ContratoId { get; set; }
    public Contrato Contrato { get; set; } = null!;
    [NotMapped]
    public string NumeroFactura => $"FAC-{Id:D8}";

    // 1. FECHAS Y PERIODO
    public DateOnly Periodo { get; set; }
    public DateOnly FechaEmision { get; set; }
    public DateOnly FechaVencimiento { get; set; }
    public DateTime FechaCreacionUtc { get; set; } = DateTime.UtcNow;
    public DateOnly? FechaPago { get; set; }

    // 2. DATOS HISTORICOS
    [StringLength(4000)]
    public string EmpresaNombre { get; set; } = "";
    [StringLength(4000)]
    public string EmpresaRazonSocial { get; set; } = "";
    [StringLength(4000)]
    public string EmpresaRnc { get; set; } = "";
    [StringLength(4000)]
    public string EmpresaDireccion { get; set; } = "";
    [StringLength(4000)]
    public string EmpresaTelefono { get; set; } = "";
    [StringLength(4000)]
    public string EmpresaCorreo { get; set; } = "";
    [StringLength(4000)]
    public string ClienteNombres { get; set; } = "";
    [StringLength(4000)]
    public string ClienteApellidos { get; set; } = "";
    [StringLength(4000)]
    public string ClienteTipoDocumento { get; set; } = "";
    [StringLength(4000)]
    public string ClienteDocumento { get; set; } = "";
    [StringLength(4000)]
    public string ClienteDireccion { get; set; } = "";
    [StringLength(4000)]
    public string ClienteTelefono { get; set; } = "";
    [StringLength(4000)]
    public string ClienteCorreo { get; set; } = "";
    [StringLength(4000)]
    public string PlanNombre { get; set; } = "";
    [StringLength(4000)]
    public string CodigoServicio { get; set; } = "";
    [StringLength(4000)]
    public string ZonaServidor { get; set; } = "";

    // 3. IMPORTES E IMPUESTOS INCLUIDOS
    [Precision(18, 2)]
    public decimal Subtotal { get; set; }
    [Precision(18, 2)]
    public decimal Itbis { get; set; }
    [Precision(18, 2)]
    public decimal Cdt { get; set; }
    [Precision(18, 2)]
    public decimal Isc { get; set; }
    [Precision(18, 2)]
    public decimal AjusteRedondeo { get; set; }
    [Precision(18, 2)]
    public decimal Total { get; set; }
    [Precision(18, 2)]
    public decimal SaldoPendiente { get; set; }
    public bool AplicaItbis { get; set; }
    public bool AplicaCdt { get; set; }
    public bool AplicaIsc { get; set; }
    [Precision(5, 2)]
    public decimal TasaItbis { get; set; }
    [Precision(5, 2)]
    public decimal TasaCdt { get; set; }
    [Precision(5, 2)]
    public decimal TasaIsc { get; set; }

    // 4. CONTROL Y ANULACION
    public bool Anulada { get; set; }
    public DateTime? FechaAnulacionUtc { get; set; }
    [StringLength(500)]
    public string MotivoAnulacion { get; set; } = "";
    [StringLength(50)]
    public string UsuarioEmision { get; set; } = "";
    [StringLength(50)]
    public string UsuarioAnulacion { get; set; } = "";
    [Timestamp]
    public byte[] Version { get; set; } = null!;
}
