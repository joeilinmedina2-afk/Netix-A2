using Netix.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Netix.Data;
using Netix.Models;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace Netix.Controllers
{
    [Authorize(Roles = "Administrador")]
    public class SistemasController : Controller
    {
        private readonly NetixDbContext _context;
        private readonly IDataProtector _protector;
        private readonly MikroTikApiService _api;

        public SistemasController(
            NetixDbContext context,
            IDataProtectionProvider dataProtection, MikroTikApiService api)
        {
            _context = context;
            _api = api;

            _protector = dataProtection.CreateProtector(
                "Netix.MikroTik.PasswordApi.v1");
        }

        // LISTADO REAL DE EQUIPOS MIKROTIK
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var equipos = await _context.MikroTiks
                .AsNoTracking()
                .OrderBy(m => m.Nombre)
                .ToListAsync();

            return View(equipos);
        }

        // 1. INVENTARIO PPPoE Y VINCULACIÓN EXISTENTE (SOLO LECTURA)
        [HttpGet]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> UsuariosPPPoE(int id)
        {
            var equipo = await _context.MikroTiks.AsNoTracking()
                .SingleOrDefaultAsync(m => m.Id == id && m.Activo && m.ControlPPPoE);
            if (equipo == null) return NotFound();
            if (string.IsNullOrEmpty(equipo.PasswordApiProtegida))
            {
                TempData["Error"] = "Configure las credenciales API.";
                return RedirectToAction(nameof(Index));
            }
            try
            {
                var usuarios = await _api.ConsultarUsuariosPPPoEAsync(equipo.DireccionIP,
                    equipo.PuertoAPI, equipo.Usuario, _protector.Unprotect(equipo.PasswordApiProtegida), equipo.UsarApiSSL);
                var conexiones = await _context.ConexionesClientes.AsNoTracking()
                    .Where(x => x.MikroTikId == id).Select(x => new { x.SecretPppoe, x.ClienteId }).ToListAsync();
                ViewData["Vinculos"] = conexiones.GroupBy(x => x.SecretPppoe, StringComparer.Ordinal)
                    .ToDictionary(g => g.Key, g => string.Join(", ", g.Select(x => x.ClienteId)), StringComparer.Ordinal);
                ViewData["Router"] = equipo.Nombre;
                ViewData["RouterId"] = id;
                return View(usuarios);
            }
            catch (Exception)
            {
                TempData["Error"] = "No se pudo consultar el inventario PPPoE. Compruebe la conexión y vuelva a intentar.";
                return RedirectToAction(nameof(Index));
            }
        }

        // 2. IMPORTAR O VINCULAR SIN MODIFICAR EL ROUTER
        private async Task<MikroTikApiService.UsuarioPPPoE?> LeerUsuario(int id, string nombre)
        {
            var equipo = await _context.MikroTiks.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id && x.Activo && x.ControlPPPoE);
            if (equipo == null || string.IsNullOrEmpty(equipo.PasswordApiProtegida)) return null;
            var lista = await _api.ConsultarUsuariosPPPoEAsync(equipo.DireccionIP, equipo.PuertoAPI, equipo.Usuario, _protector.Unprotect(equipo.PasswordApiProtegida), equipo.UsarApiSSL);
            return lista.SingleOrDefault(x => x.Nombre == nombre && x.Servicio == "pppoe");
        }

        [HttpGet, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> ImportarPPPoE(int id, string nombre)
        {
            try
            {
                var u = await LeerUsuario(id, nombre);
                if (u == null) return NotFound();
                ViewData["RouterId"] = id;
                ViewData["Planes"] = (await _context.PlanesInternet.AsNoTracking().Where(x => x.Disponible).ToListAsync()).Where(x => x.Perfil == u.Perfil).ToList();
                ViewData["Clientes"] = await _context.Clientes.AsNoTracking().Where(x => x.Activo && !_context.ConexionesClientes.Any(c => c.ClienteId == x.Id) && !_context.Contratos.Any(c => c.ClienteId == x.Id)).OrderBy(x => x.Nombres).ToListAsync();
                return View(u);
            }
            catch (Exception) { TempData["Error"] = "No se pudo consultar el usuario."; return RedirectToAction(nameof(UsuariosPPPoE), new { id }); }
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ImportarPPPoE(int id, string nombre, int planId, int? clienteId, string? nombres, string? apellidos, bool confirmar)
        {
            IActionResult Error(string mensaje) { TempData["Error"] = mensaje; return RedirectToAction(nameof(ImportarPPPoE), new { id, nombre }); }
            if (!ModelState.IsValid || !confirmar || string.IsNullOrWhiteSpace(nombre) || nombre.Length > 100) return Error("Confirme los datos de importación.");
            nombres = nombres?.Trim(); apellidos = apellidos?.Trim();
            if (!clienteId.HasValue && (string.IsNullOrWhiteSpace(nombres) || string.IsNullOrWhiteSpace(apellidos) || nombres.Length > 50 || apellidos.Length > 50)) return Error("Introduzca nombres y apellidos válidos.");
            try
            {
                var u = await LeerUsuario(id, nombre);
                if (u == null || u.Deshabilitado) return Error("Usuario inexistente o deshabilitado. Revise su estado antes de importar.");
                if (!System.Net.IPAddress.TryParse(u.IPConfigurada, out var ip) || ip.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork || ip.ToString() != u.IPConfigurada) return Error("Esta importación requiere una IP fija IPv4.");
                await using var tx = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
                var equipo = await _context.MikroTiks.SingleOrDefaultAsync(x => x.Id == id && x.Activo && x.ControlPPPoE);
                var plan = await _context.PlanesInternet.SingleOrDefaultAsync(x => x.Id == planId && x.Disponible);
                if (equipo == null || plan == null || plan.Perfil != u.Perfil) return Error("Seleccione un plan cuyo perfil coincida exactamente con MikroTik.");
                if (await _context.ConexionesClientes.AnyAsync(x => x.SecretPppoe == nombre || (x.MikroTikId == id && x.RemoteAddressPppoe == u.IPConfigurada))) return Error("El usuario o la IP ya está registrado en Netix.");
                Cliente cliente;
                if (clienteId.HasValue)
                {
                    var existente = await _context.Clientes.SingleOrDefaultAsync(x => x.Id == clienteId.Value && x.Activo);
                    if (existente == null || await _context.ConexionesClientes.AnyAsync(x => x.ClienteId == clienteId.Value) || await _context.Contratos.AnyAsync(x => x.ClienteId == clienteId.Value)) return Error("El cliente no está disponible para vinculación.");
                    cliente = existente;
                }
                else
                {
                    cliente = new Cliente { Nombres = nombres!, Apellidos = apellidos!, Activo = true };
                    _context.Clientes.Add(cliente);
                    await _context.SaveChangesAsync();
                }
                _context.ConexionesClientes.Add(new ConexionCliente { ClienteId = cliente.Id, MikroTikId = id, PlanInternetId = planId, SecretPppoe = u.Nombre, RemoteAddressPppoe = u.IPConfigurada, Activa = true });
                if (!await _context.FacturacionesClientes.AnyAsync(x => x.ClienteId == cliente.Id))
                    _context.FacturacionesClientes.Add(new FacturacionCliente { ClienteId = cliente.Id, TipoFacturacion = equipo.TipoFacturacion, PeriodoFacturacion = "MesActual" });
                await _context.SaveChangesAsync();
                await tx.CommitAsync();
                TempData["Exito"] = "Cliente vinculado correctamente. MikroTik no fue modificado.";
                return RedirectToAction(nameof(UsuariosPPPoE), new { id });
            }
            catch (Exception) { return Error("No se pudo completar la importación. Revise los datos y vuelva a consultar el inventario."); }
        }

        // FORMULARIO AGREGAR MIKROTIK
        [HttpGet]
        public IActionResult Crear()
        {
            return View(new MikroTik());
        }

        // REGISTRAR MIKROTIK
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Crear(
            MikroTik datos,
            string? passwordApi, bool comprobar = false)
        {
            NormalizarDatos(datos);
            ValidarDatos(datos);

            if (await _context.MikroTiks.AnyAsync(
                m => m.DireccionIP == datos.DireccionIP))
            {
                ModelState.AddModelError(
                    nameof(datos.DireccionIP),
                    "Esta dirección IP ya está registrada.");
            }

            if (!ModelState.IsValid)
                return View(datos);

            // Evitar valores enviados indebidamente.
            datos.Id = 0;
            datos.Activo = true;
            datos.UltimaConexion = null;
            datos.PasswordApiProtegida = null;

            if (!string.IsNullOrEmpty(passwordApi))
            {
                datos.PasswordApiProtegida =
                    _protector.Protect(passwordApi);
            }

            _context.MikroTiks.Add(datos);

            await _context.SaveChangesAsync();

            TempData["Exito"] =
                "MikroTik registrado correctamente.";

            if (comprobar) await VerificarAsync(datos);
            return RedirectToAction(nameof(Index));
        }

        // CARGAR MIKROTIK EXISTENTE
        [HttpGet]
        public async Task<IActionResult> Editar(int id)
        {
            var equipo = await _context.MikroTiks
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == id);

            if (equipo == null)
                return NotFound();

            ViewBag.EsEdicion = true;

            ViewBag.TienePassword =
                !string.IsNullOrEmpty(
                    equipo.PasswordApiProtegida);

            // Nunca enviar la contraseña protegida a la vista.
            equipo.PasswordApiProtegida = null;

            return View("Crear", equipo);
        }

        // GUARDAR CAMBIOS DEL MIKROTIK
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Editar(
            int id,
            MikroTik datos,
            string? passwordApi, bool comprobar = false)
        {
            var equipo = await _context.MikroTiks
                .FirstOrDefaultAsync(m => m.Id == id);

            if (equipo == null)
                return NotFound();

            NormalizarDatos(datos);
            ValidarDatos(datos);

            if (await _context.MikroTiks.AnyAsync(
                m => m.Id != id &&
                m.DireccionIP == datos.DireccionIP))
            {
                ModelState.AddModelError(
                    nameof(datos.DireccionIP),
                    "Esta dirección IP pertenece a otro MikroTik.");
            }

            if (!ModelState.IsValid)
            {
                datos.Id = id;
                datos.PasswordApiProtegida = null;

                ViewBag.EsEdicion = true;

                ViewBag.TienePassword =
                    !string.IsNullOrEmpty(
                        equipo.PasswordApiProtegida);

                return View("Crear", datos);
            }

            // INVALIDAR COMPROBACIÓN SI CAMBIA EL ACCESO
            if (equipo.DireccionIP != datos.DireccionIP || equipo.Usuario != datos.Usuario || equipo.PuertoAPI != datos.PuertoAPI || equipo.UsarApiSSL != datos.UsarApiSSL || !string.IsNullOrEmpty(passwordApi))
                equipo.UltimaConexion = null;
            // INFORMACIÓN GENERAL
            equipo.Nombre = datos.Nombre;
            equipo.DireccionIP = datos.DireccionIP;
            equipo.IPRespaldo = datos.IPRespaldo;
            equipo.Usuario = datos.Usuario;
            equipo.PuertoAPI = datos.PuertoAPI;
            equipo.UsarApiSSL = datos.UsarApiSSL;
            equipo.InterfazLAN = datos.InterfazLAN;
            equipo.RangosIP = datos.RangosIP;
            equipo.VersionRouterOS = datos.VersionRouterOS;
            equipo.Zona = datos.Zona;
            equipo.Comentarios = datos.Comentarios;

            // Actualizar contraseña solamente si se introduce otra.
            if (!string.IsNullOrEmpty(passwordApi))
            {
                equipo.PasswordApiProtegida =
                    _protector.Protect(passwordApi);
            }

            // FUNCIONES DEL ROUTER
            equipo.ControlPPPoE = datos.ControlPPPoE;
            equipo.ControlSimpleQueue = datos.ControlSimpleQueue;
            equipo.ControlHotSpot = datos.ControlHotSpot;
            equipo.ControlDHCP = datos.ControlDHCP;
            equipo.HabilitarIPv6 = datos.HabilitarIPv6;

            // FACTURACIÓN - ZONA
            equipo.TipoFacturacion = datos.TipoFacturacion;

            equipo.DiaGeneracionFactura =
                datos.DiaGeneracionFactura;

            equipo.DiaPago = datos.DiaPago;
            equipo.DiaRecordatorio = datos.DiaRecordatorio;
            equipo.DiaCorte = datos.DiaCorte;

            equipo.FacturasVencidasParaCorte =
                datos.FacturasVencidasParaCorte;

            equipo.PorcentajeImpuesto =
                datos.PorcentajeImpuesto;

            // AUTOMATIZACIÓN
            equipo.GenerarFacturasAutomaticamente =
                datos.GenerarFacturasAutomaticamente;

            equipo.RealizarCortesAutomaticamente =
                datos.RealizarCortesAutomaticamente;

            equipo.EnviarRecordatorios =
                datos.EnviarRecordatorios;

            await _context.SaveChangesAsync();

            TempData["Exito"] =
                "MikroTik actualizado correctamente.";

            if (comprobar) await VerificarAsync(equipo);
            return RedirectToAction(nameof(Index));
        }

        // COMPROBACIÓN REAL DE API
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Comprobar(int id)
        {
            var equipo = await _context.MikroTiks.FindAsync(id);
            if (equipo == null) return NotFound();
            await VerificarAsync(equipo);
            return RedirectToAction(nameof(Index));
        }

        private async Task VerificarAsync(MikroTik equipo)
        {
            if (!equipo.Activo || string.IsNullOrEmpty(equipo.PasswordApiProtegida))
            { TempData["Error"] = "Equipo inactivo o sin credenciales."; return; }
            string clave;
            try { clave = _protector.Unprotect(equipo.PasswordApiProtegida); }
            catch (System.Security.Cryptography.CryptographicException)
            { TempData["Error"] = "No se pudo descifrar la contraseña guardada."; return; }
            if (!await _api.ProbarConexionAsync(equipo.DireccionIP, equipo.PuertoAPI))
            { TempData["Error"] = "El puerto TCP no responde. Compruebe la red y el acceso API."; return; }
            try
            {
                var resultado = await _api.ConsultarDatosRouterAsync(equipo.DireccionIP, equipo.PuertoAPI, equipo.Usuario, clave, equipo.UsarApiSSL);
                equipo.VersionRouterOS = resultado.Version;
                equipo.UltimaConexion = DateTime.UtcNow;
                await _context.SaveChangesAsync();
                TempData["Exito"] = $"API comprobada: {resultado.Identidad}. RouterOS {resultado.Version}.";
            }
            catch (DbUpdateException) { TempData["Error"] = "API consultada, pero no se pudo guardar el resultado."; }
            catch (Exception) { TempData["Error"] = "TCP responde, pero falló la autenticación, SSL o consulta API. Revise las credenciales y permisos."; }
        }

        // CONSULTAS DE SOLO LECTURA
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ConsultarIP(int id)
        {
            var e = await _context.MikroTiks.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id && x.Activo && x.ControlPPPoE);
            if (e == null || string.IsNullOrEmpty(e.PasswordApiProtegida)) return NotFound();
            try
            {
                var reservadas = await _context.ConexionesClientes.Where(x => x.MikroTikId == id).Select(x => x.RemoteAddressPppoe).ToListAsync();
                var pools = await _api.ConsultarIPsDisponiblesAsync(e.DireccionIP, e.PuertoAPI, e.Usuario, _protector.Unprotect(e.PasswordApiProtegida), e.UsarApiSSL, reservadas.OfType<string>());
                ViewBag.Nombre = e.Nombre;
                return View("ConsultarIP", pools);
            }
            catch (Exception) { TempData["Error"] = "No se pudo consultar los pools PPPoE. Compruebe la conexión y permisos."; return RedirectToAction(nameof(Index)); }
        }

        // NORMALIZAR CAMPOS
        private void NormalizarDatos(MikroTik datos)
        {
            datos.Nombre = datos.Nombre?.Trim() ?? "";
            datos.DireccionIP = datos.DireccionIP?.Trim() ?? "";
            datos.IPRespaldo = datos.IPRespaldo?.Trim() ?? "";
            datos.Usuario = datos.Usuario?.Trim() ?? "";
            datos.Zona = datos.Zona?.Trim() ?? "";
            datos.InterfazLAN = datos.InterfazLAN?.Trim() ?? "";
            datos.RangosIP = datos.RangosIP?.Trim() ?? "";
            datos.VersionRouterOS = datos.VersionRouterOS?.Trim() ?? "";
            datos.Comentarios = datos.Comentarios?.Trim() ?? "";

            ModelState.Remove(nameof(datos.IPRespaldo));
            ModelState.Remove(nameof(datos.Zona));
            ModelState.Remove(nameof(datos.InterfazLAN));
            ModelState.Remove(nameof(datos.RangosIP));
            ModelState.Remove(nameof(datos.VersionRouterOS));
            ModelState.Remove(nameof(datos.Comentarios));
            ModelState.Remove(nameof(datos.PasswordApiProtegida));
        }

        // VALIDAR CONFIGURACIÓN
        private void ValidarDatos(MikroTik datos)
        {
            if (string.IsNullOrWhiteSpace(datos.Nombre))
            {
                ModelState.AddModelError(
                    nameof(datos.Nombre),
                    "Indique el nombre del MikroTik.");
            }

            if (string.IsNullOrWhiteSpace(datos.DireccionIP) ||
                Uri.CheckHostName(datos.DireccionIP) ==
                UriHostNameType.Unknown)
            {
                ModelState.AddModelError(
                    nameof(datos.DireccionIP),
                    "Introduzca una IP o dominio válido.");
            }

            if (string.IsNullOrWhiteSpace(datos.Usuario))
            {
                ModelState.AddModelError(
                    nameof(datos.Usuario),
                    "Indique el usuario del MikroTik.");
            }

            if (datos.PuertoAPI < 1 ||
                datos.PuertoAPI > 65535)
            {
                ModelState.AddModelError(
                    nameof(datos.PuertoAPI),
                    "El puerto API no es válido.");
            }

            if (datos.PorcentajeImpuesto < 0 ||
                datos.PorcentajeImpuesto > 100)
            {
                ModelState.AddModelError(
                    nameof(datos.PorcentajeImpuesto),
                    "El impuesto debe estar entre 0 y 100.");
            }

            if (datos.DiaGeneracionFactura < 1 ||
                datos.DiaGeneracionFactura > 31 ||
                datos.DiaPago < 1 ||
                datos.DiaPago > 31 ||
                datos.DiaRecordatorio < 1 ||
                datos.DiaRecordatorio > 31 ||
                datos.DiaCorte < 1 ||
                datos.DiaCorte > 31)
            {
                ModelState.AddModelError(
                    "",
                    "Los días deben estar entre 1 y 31.");
            }

            if (datos.FacturasVencidasParaCorte < 1 ||
                datos.FacturasVencidasParaCorte > 12)
            {
                ModelState.AddModelError(
                    nameof(datos.FacturasVencidasParaCorte),
                    "Seleccione entre 1 y 12 facturas.");
            }

            if (datos.TipoFacturacion != "Prepago" &&
                datos.TipoFacturacion != "Postpago")
            {
                ModelState.AddModelError(
                    nameof(datos.TipoFacturacion),
                    "Seleccione un tipo de facturación válido.");
            }
        }
    }
}