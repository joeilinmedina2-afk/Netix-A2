using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Netix.Services;
namespace Netix.Models;
public class Empresa : IValidatableObject
{
    public int Id { get; set; } = 1;
    [Required(ErrorMessage = "Introduzca el nombre comercial."), StringLength(150)] public string NombreComercial { get; set; } = "";
    [Required(ErrorMessage = "Introduzca la razón social."), StringLength(150)] public string RazonSocial { get; set; } = "";
    [Required(ErrorMessage = "Introduzca el RNC."), StringLength(20)] public string Rnc { get; set; } = "";
    [Required(ErrorMessage = "Introduzca el teléfono."), StringLength(20)] public string Telefono { get; set; } = "";
    [StringLength(20)] public string? WhatsApp { get; set; }
    [Required(ErrorMessage = "Introduzca el correo."), EmailAddress(ErrorMessage = "Correo no válido."), StringLength(150)] public string Correo { get; set; } = "";
    [Required(ErrorMessage = "Introduzca la dirección."), StringLength(300)] public string Direccion { get; set; } = "";
    [Required(ErrorMessage = "Introduzca el representante legal."), StringLength(150)] public string RepresentanteLegal { get; set; } = "";
    public DateTime FechaActualizacionUtc { get; set; }
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (!ValidacionesNetix.Rnc(Rnc)) yield return new ValidationResult("RNC o cédula fiscal no supera la validación.", new[] { nameof(Rnc) });
        if (!ValidacionesNetix.TelefonoDominicano(Telefono)) yield return new ValidationResult("Introduzca un teléfono dominicano válido.", new[] { nameof(Telefono) });
        if (!string.IsNullOrWhiteSpace(WhatsApp) && !ValidacionesNetix.TelefonoDominicano(WhatsApp)) yield return new ValidationResult("Introduzca un número dominicano válido.", new[] { nameof(WhatsApp) });
        if (!System.Text.RegularExpressions.Regex.IsMatch(RepresentanteLegal ?? "", @"\A[\p{L}\p{M} .’'\-]+\z")) yield return new ValidationResult("El nombre del representante no debe contener números.", new[] { nameof(RepresentanteLegal) });
    }
}
