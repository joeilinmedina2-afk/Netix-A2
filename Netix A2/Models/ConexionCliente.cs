
using System;
using System.ComponentModel.DataAnnotations;

namespace Netix.Models
{
    public class ConexionCliente
    {
        public int Id { get; set; }

        // CLIENTE PROPIETARIO DE LA CONEXIÓN
        public int ClienteId { get; set; }

        public Cliente Cliente { get; set; } = null!;

        // SERVIDOR MIKROTIK
        public int MikroTikId { get; set; }

        public MikroTik MikroTik { get; set; } = null!;

        // PLAN CONTRATADO
        public int PlanInternetId { get; set; }

        public PlanInternet PlanInternet { get; set; } = null!;

        // DATOS PPPoE
        [Required]
        [StringLength(100)]
        public string SecretPppoe { get; set; } = string.Empty;

        // CONTRASEÑA PPPoE CIFRADA
        public string? PasswordPppoeProtegida { get; set; }

        [StringLength(100)]
        public string? RemoteAddressPppoe { get; set; }

        [StringLength(100)]
        public string? RouterCliente { get; set; }

        // ESTADO DE LA CONEXIÓN
        public bool Activa { get; set; } = true;

        public DateTime FechaCreacion { get; set; }
            = DateTime.UtcNow;
    }
}
