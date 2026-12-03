// Modelo persistente de contratos de Netix.
using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
namespace Netix.Models;
public class Contrato
{
    public int Id { get; set; }
    public int ClienteId { get; set; }
    public int PlanInternetId { get; set; }
    public DateTime FechaCreacionUtc { get; set; }
    public DateOnly FechaContrato { get; set; }
    public DateOnly? FechaVencimiento { get; set; }
    // Número de presentación derivado de la clave asignada por SQL Server.
    public string NumeroContrato => $"CON-{Id:D8}";
    // Copia histórica de los datos empresariales al registrar el contrato.
    [StringLength(4000)]
    public string EmpresaNombre { get; set; } = "";
    [StringLength(4000)]
    public string EmpresaRnc { get; set; } = "";
    [StringLength(4000)]
    public string EmpresaTelefono { get; set; } = "";
    [StringLength(4000)]
    public string EmpresaCorreo { get; set; } = "";
    [StringLength(4000)]
    public string EmpresaDireccion { get; set; } = "";
    // Copia histórica de los datos personales del cliente.
    [StringLength(4000)]
    public string ClienteNombres { get; set; } = "";
    [StringLength(4000)]
    public string ClienteApellidos { get; set; } = "";
    [StringLength(4000)]
    public string ClienteTipoDocumento { get; set; } = "";
    [StringLength(4000)]
    public string ClienteDocumento { get; set; } = "";
    [StringLength(4000)]
    public string ClienteTelefono { get; set; } = "";
    [StringLength(4000)]
    public string ClienteCorreo { get; set; } = "";
    [StringLength(4000)]
    public string ClienteDireccion { get; set; } = "";
    // Condiciones del plan, velocidades y cargos acordados.
    [StringLength(4000)]
    public string TipoServicio { get; set; } = "";
    [StringLength(4000)]
    public string VelocidadDescarga { get; set; } = "";
    [StringLength(4000)]
    public string VelocidadSubida { get; set; } = "";
    [Precision(18, 2)]
    [Range(typeof(decimal), "0", "9999999999999999.99")]
    public decimal Mensualidad { get; set; }
    [Precision(18, 2)]
    [Range(typeof(decimal), "0", "9999999999999999.99")]
    public decimal CostoInstalacion { get; set; }
    public DateOnly? FechaActivacion { get; set; }
    [StringLength(4000)]
    public string FormaPago { get; set; } = "";
    // Inventario y condiciones del equipo entregado.
    [StringLength(4000)]
    public string TipoEquipo { get; set; } = "";
    [StringLength(4000)]
    public string MarcaEquipo { get; set; } = "";
    [StringLength(4000)]
    public string ModeloEquipo { get; set; } = "";
    [StringLength(4000)]
    public string NumeroSerieEquipo { get; set; } = "";
    [StringLength(4000)]
    public string PropiedadEquipo { get; set; } = "";
    [StringLength(4000)]
    public string EstadoEquipo { get; set; } = "";
    [StringLength(4000)]
    public string ObservacionesEquipo { get; set; } = "";
    // Vigencia, renovación y cancelación.
    public DateOnly? FechaInicioVigencia { get; set; }
    [StringLength(4000)]
    public string DuracionContrato { get; set; } = "";
    [StringLength(4000)]
    public string RenovacionContrato { get; set; } = "";
    [Range(0, 365)]
    public int AvisoCancelacionDias { get; set; }
    [StringLength(4000)]
    public string CondicionesCancelacion { get; set; } = "";
    // Condiciones de facturación, pago y suspensión.
    [Range(0, 365)]
    public int DiaPago { get; set; }
    [Range(0, 365)]
    public int DiasGracia { get; set; }
    [Range(0, 365)]
    public int AvisoVencimientoDias { get; set; }
    [Precision(18, 2)]
    [Range(typeof(decimal), "0", "9999999999999999.99")]
    public decimal CostoReconexion { get; set; }
    [StringLength(4000)]
    public string PoliticaSuspension { get; set; } = "";
    [StringLength(4000)]
    public string MedioNotificacion { get; set; } = "";
    [StringLength(4000)]
    public string CondicionesPago { get; set; } = "";
    // Derechos, obligaciones y soporte.
    [StringLength(4000)]
    public string ObligacionesEmpresa { get; set; } = "";
    [StringLength(4000)]
    public string ObligacionesCliente { get; set; } = "";
    [StringLength(4000)]
    public string CondicionesServicio { get; set; } = "";
    [StringLength(4000)]
    public string SoporteTecnico { get; set; } = "";
    // Protección de datos y aceptación.
    [StringLength(4000)]
    public string PoliticaDatos { get; set; } = "";
    public bool AceptaPoliticaDatos { get; set; }
    // Datos de firma; no constituyen una firma electrónica.
    [StringLength(4000)]
    public string NombreFirmanteCliente { get; set; } = "";
    public DateOnly? FechaFirmaCliente { get; set; }
    [StringLength(4000)]
    public string NombreRepresentante { get; set; } = "";
    public DateOnly? FechaFirmaEmpresa { get; set; }
    [StringLength(4000)]
    public string LugarFirma { get; set; } = "";
    public bool AceptaCondiciones { get; set; }
    [StringLength(4000)]
    public string Observaciones { get; set; } = "";
    [StringLength(4000)]
    public string EstadoRegistro { get; set; } = "";
    // Datos históricos adicionales de empresa y plan.
    [StringLength(4000)]
    public string EmpresaRazonSocial { get; set; } = "";
    [StringLength(4000)]
    public string PlanNombre { get; set; } = "";
    // Preferencias de notificación; no ejecutan envíos.
    public bool EnviarCorreo { get; set; }
    public bool EnviarWhatsApp { get; set; }
    public bool EnviarSms { get; set; }
    public bool AplicaItbis { get; set; }
    public bool AplicaCdt { get; set; }
    public bool AplicaIsc { get; set; }
}
