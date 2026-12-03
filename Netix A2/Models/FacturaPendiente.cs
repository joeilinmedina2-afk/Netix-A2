namespace Netix.Models
{

   //MODELO DE FACTURA PENDIENTE 

    public class FacturaPendiente
    {
        public int Id { get; set; }

        public string NumeroFactura { get; set; } = "";

        public string NombreCliente { get; set; } = "";

        public string CodigoServicio { get; set; } = "";

        public string EstadoServicio { get; set; } = "";

        public string IpServicio { get; set; } = "";

        public string ZonaServidor { get; set; } = "";

        public decimal Total { get; set; }

        public decimal SaldoPendiente { get; set; }

        public DateTime FechaVencimiento { get; set; }

        public string EstadoFactura { get; set; } = "Pendiente";
    }
}
