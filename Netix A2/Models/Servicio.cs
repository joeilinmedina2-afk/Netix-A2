using System.ComponentModel.DataAnnotations;
namespace Netix.Models
{
    public class Servicio
    {
        public int Id { get; set; }
        [Required(ErrorMessage = "Debe escribir el nombre del servicio.")]
        [StringLength(150)]
        public string Nombre { get; set; } = "";
        [StringLength(1000)]
        public string? DescripcionFactura { get; set; }
    }
}
