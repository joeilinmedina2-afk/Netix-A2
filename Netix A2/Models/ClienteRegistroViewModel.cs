using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Netix.Models;

public class ClienteRegistroViewModel
{
    // DATOS PERSONALES Y CONEXIÓN
    [Required]
    [StringLength(50)]
    public string Nombres { get; set; } = string.Empty;
    [Required]
    [StringLength(50)]
    public string Apellidos { get; set; } = string.Empty;
    [StringLength(20)]
    public string? TipoDocumento { get; set; }
    [StringLength(20)]
    public string? NumeroDocumento { get; set; }
    [StringLength(20)]
    public string? Telefono { get; set; }
    [EmailAddress]
    [StringLength(100)]
    public string? Correo { get; set; }
    [StringLength(150)]
    public string? Direccion { get; set; }
    [StringLength(80)]
    public string? BarrioLocalidadDepartamento { get; set; }
    [StringLength(100)]
    public string? ProvinciaId { get; set; }
    [StringLength(100)]
    public string? CiudadMunicipio { get; set; }
    [StringLength(20)]
    public string? CodigoPostal { get; set; }
    [StringLength(50)]
    public string? FormaContratacion { get; set; }
    [Required]
    [StringLength(100)]
    public string SecretPppoe { get; set; } = string.Empty;
    [Required]
    [StringLength(128)]
    public string PasswordPppoe { get; set; } = string.Empty;
    [StringLength(100)]
    public string? RemoteAddressPppoe { get; set; }
    [StringLength(100)]
    public string? RouterCliente { get; set; }
    [Required]
    public int? ZonaSeleccionada { get; set; }
    [Required]
    public int? PlanInternet { get; set; }
    // Vincula un Secret existente sin modificarlo en MikroTik.
    public bool VincularPppoeExistente { get; set; }

    // DATOS DE FACTURACIÓN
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
    [Range(0, 100)]
    public decimal Impuestos { get; set; }
}
