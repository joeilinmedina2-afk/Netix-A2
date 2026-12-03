namespace Netix.Models
{
    public class PlanInternet
    {
        public int Id { get; set; }

        // Configuración básica PPPoE
        public string Nombre { get; set; } = "";
        public decimal Precio { get; set; }
        public string Perfil { get; set; } = "";
        public string VelocidadBajada { get; set; } = "";
        public string VelocidadSubida { get; set; } = "";
        public string AddressList { get; set; } = "";
        public string Dhcpv6Pool { get; set; } = "";
        public string FolioInterno { get; set; } = "";
        public string Descripcion { get; set; } = "";

        // Configuración avanzada
        public int Reuso { get; set; } = 1;
        public bool UsarReglasNetix { get; set; } = true;

        public string LimitSubida { get; set; } = "0";
        public string LimitBajada { get; set; } = "0";

        public string BurstLimitSubida { get; set; } = "0";
        public string BurstLimitBajada { get; set; } = "0";

        public string BurstThresholdSubida { get; set; } = "0";
        public string BurstThresholdBajada { get; set; } = "0";

        public int BurstTimeSubida { get; set; } = 10;
        public int BurstTimeBajada { get; set; } = 10;

        public string QueueTypeSubida { get; set; } = "default-small";
        public string QueueTypeBajada { get; set; } = "default-small";

        public string Parent { get; set; } = "none";
        public int PrioridadBajada { get; set; } = 8;

        public bool Disponible { get; set; } = true;
    }
}
