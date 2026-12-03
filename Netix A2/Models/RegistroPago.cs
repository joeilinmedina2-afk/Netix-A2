using System;
using System.ComponentModel.DataAnnotations;

namespace Netix.Models
{
    // MODELO DE REGISTRO DE PAGOS
    
    public class RegistroPago
    {
        public int FacturaId { get; set; }

        public string NumeroFactura { get; set; } = "";

        public string NombreCliente { get; set; } = "";

        public string CodigoServicio { get; set; } = "";

        public decimal SaldoPendiente { get; set; }

        [Required(ErrorMessage = "Seleccione la forma de pago.")]
        public string FormaPago { get; set; } = "";

        [Required(ErrorMessage = "Seleccione una acción.")]
        public string AccionPago { get; set; } = "";

        public string ReferenciaPago { get; set; } = "";

        [Range(0.01, 999999999,
            ErrorMessage = "El monto debe ser mayor que cero.")]
        public decimal MontoPagado { get; set; }

        public DateTime FechaPago { get; set; } = DateTime.Now;

        public string TipoComprobante { get; set; } = "Ninguno";
    }
}

