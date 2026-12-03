
using System;
using System.ComponentModel.DataAnnotations;

namespace Netix.Models
{
    public class Cliente
    {
        public int Id { get; set; }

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

        public DateTime FechaRegistro { get; set; }
            = DateTime.UtcNow;

        public bool Activo { get; set; } = true;
    }
}
