using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Netix.Models;

public class FacturacionCliente
{
    public int Id { get; set; }
    public int ClienteId { get; set; }
    [ForeignKey(nameof(ClienteId))]
    public Cliente Cliente { get; set; } = null!;
    [StringLength(20)]
    public string TipoFacturacion { get; set; } = "Prepago";
    [Required, RegularExpression("^(MesActual|MesSiguiente)$")]
    [StringLength(20)]
    public string PeriodoFacturacion { get; set; } = "MesActual";
    [StringLength(50)]
    public string? TipoAviso { get; set; }
    public int? DiaFacturacion { get; set; }
    public int? DiaPago { get; set; }
    public int? DiaRecordatorio { get; set; }
    public int? DiaCorte { get; set; }
    public int? FacturasVencidas { get; set; }
    public TimeSpan? HoraFacturacion { get; set; }
    public TimeSpan? HoraRecordatorio { get; set; }
    public TimeSpan? HoraCorte { get; set; }
    public bool NotificacionesPush { get; set; }
    public bool CorteAutomatico { get; set; }
    public bool FacturacionAutomatica { get; set; }
    public bool AvisosPantalla { get; set; }
    public bool RecordatoriosAutomaticos { get; set; }
    public bool AvisoCorte { get; set; }
    public bool CorreoCorte { get; set; }
    public bool CorreoFacturas { get; set; }
    public bool CorreoAvisos { get; set; }
    [Column(TypeName = "decimal(5,2)")]
    public decimal Impuestos { get; set; }
}
