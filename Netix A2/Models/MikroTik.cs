
using System;

namespace Netix.Models
{
    public class MikroTik
    {
        public int Id { get; set; }

        // INFORMACIÓN GENERAL
        public string Nombre { get; set; } = "";

        public string DireccionIP { get; set; } = "";

        public string IPRespaldo { get; set; } = "";

        public string Usuario { get; set; } = "";

        // CONTRASEÑA API PROTEGIDA
        public string? PasswordApiProtegida { get; set; }

        public int PuertoAPI { get; set; } = 8729;

        public bool UsarApiSSL { get; set; } = true;

        public string InterfazLAN { get; set; } = "";

        public string RangosIP { get; set; } = "";

        public string VersionRouterOS { get; set; } = "";

        public string Zona { get; set; } = "";

        public string Comentarios { get; set; } = "";

        // FUNCIONES DEL ROUTER
        public bool ControlPPPoE { get; set; } = true;

        public bool ControlSimpleQueue { get; set; }

        public bool ControlHotSpot { get; set; }

        public bool ControlDHCP { get; set; }

        public bool HabilitarIPv6 { get; set; }

        // FACTURACIÓN - ZONA
        public string TipoFacturacion { get; set; } = "Prepago";

        public int DiaGeneracionFactura { get; set; } = 25;

        public int DiaPago { get; set; } = 1;

        public int DiaRecordatorio { get; set; } = 26;

        public int DiaCorte { get; set; } = 8;

        public int FacturasVencidasParaCorte { get; set; } = 1;

        public decimal PorcentajeImpuesto { get; set; }

        // AUTOMATIZACIÓN
        public bool GenerarFacturasAutomaticamente { get; set; }

        public bool RealizarCortesAutomaticamente { get; set; }

        public bool EnviarRecordatorios { get; set; }

        // ESTADO DEL EQUIPO
        public bool Activo { get; set; } = true;

        public DateTime? UltimaConexion { get; set; }
    }
}
