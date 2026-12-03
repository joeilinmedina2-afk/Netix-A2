using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Netix.Data;
using Netix.Models;

namespace Netix.Controllers;

[Authorize(Roles = "Administrador")]
public class NotificacionesController(NetixDbContext db, IDataProtectionProvider proteccion) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var configuraciones = await db.ConfiguracionesNotificacion
            .AsNoTracking()
            .OrderBy(x => x.Canal)
            .ToListAsync();

        return View(configuraciones);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Guardar(
        string canal,
        string? proveedor,
        string? usuario,
        string? remitente,
        int? puerto,
        string? credencial)
    {
        canal = (canal ?? string.Empty).Trim();
        proveedor = (proveedor ?? string.Empty).Trim();
        usuario = (usuario ?? string.Empty).Trim();
        remitente = (remitente ?? string.Empty).Trim();

        if (canal is not ("Correo" or "WhatsApp" or "SMS") ||
            proveedor.Length > 250 ||
            usuario.Length > 250 ||
            remitente.Length > 250 ||
            (credencial?.Length ?? 0) > 4096 ||
            (canal == "Correo" && (puerto is null or < 1 or > 65535)))
        {
            TempData["Error"] = "Revise los datos de configuración.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            var item = await db.ConfiguracionesNotificacion
                .SingleOrDefaultAsync(x => x.Canal == canal);

            if (item is null)
            {
                item = new ConfiguracionNotificacion { Canal = canal };
                db.ConfiguracionesNotificacion.Add(item);
            }

            item.Proveedor = proveedor;
            item.Usuario = usuario;
            item.Remitente = remitente;
            item.Puerto = canal == "Correo" ? puerto : null;

            // Si se deja vacía, se conserva la credencial previamente guardada.
            if (!string.IsNullOrWhiteSpace(credencial))
            {
                item.CredencialProtegida = proteccion
                    .CreateProtector("Netix.Notificaciones.v1", canal)
                    .Protect(credencial);
            }

            item.FechaActualizacionUtc = DateTime.UtcNow;
            await db.SaveChangesAsync();

            TempData["Mensaje"] =
                "Configuración guardada correctamente. El envío de mensajes permanece deshabilitado hasta configurar un proveedor de envío.";
        }
        catch (DbUpdateException)
        {
            TempData["Error"] =
                "No fue posible guardar la configuración. Revise los datos e intente nuevamente.";
        }

        return RedirectToAction(nameof(Index));
    }
}
