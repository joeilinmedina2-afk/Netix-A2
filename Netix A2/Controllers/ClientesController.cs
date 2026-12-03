using System;
using Microsoft.Extensions.Logging;
using System.Linq;
using System.Collections.Generic;
using Netix.Services;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Netix.Data;
using Netix.Models;

namespace Netix.Controllers
{
    [Authorize(Roles = "Administrador,Secretaria")]
    public class ClientesController : Controller
    {
        private readonly NetixDbContext _context;
        private readonly IDataProtector _protector;
        private readonly IDataProtector _protectorApi;
        private readonly MikroTikApiService _api;
        private readonly ILogger<ClientesController> _logger;

        public ClientesController(NetixDbContext context, IDataProtectionProvider dataProtectionProvider, MikroTikApiService api, ILogger<ClientesController> logger)
        {
            _context = context;
            _api = api;
            _logger = logger;
            _protectorApi = dataProtectionProvider.CreateProtector("Netix.MikroTik.PasswordApi.v1");
            _protector = dataProtectionProvider.CreateProtector("Netix.ConexionesClientes.PasswordPppoe.v1");
        }

        // 1. EJECUTAR CAMBIOS PPPoE EN EL ROUTER SELECCIONADO.
        private async Task CambiarPPPoE(int routerId, int planId, string nombre, string accion, string? clave, string? ip)
        {
            var router = await _context.MikroTiks.AsNoTracking().SingleAsync(x => x.Id == routerId);
            var plan = await _context.PlanesInternet.AsNoTracking().SingleAsync(x => x.Id == planId);
            if (!router.Activo || !router.ControlPPPoE || string.IsNullOrWhiteSpace(router.PasswordApiProtegida) || string.IsNullOrWhiteSpace(plan.Perfil))
                throw new InvalidOperationException("Configuración PPPoE incompleta.");
            await _api.AdministrarPPPoEAsync(router.DireccionIP, router.PuertoAPI, router.Usuario,
                _protectorApi.Unprotect(router.PasswordApiProtegida), router.UsarApiSSL, nombre, accion, plan.Perfil, clave, ip);
        }

        // 3. VALIDAR DATOS PERSONALES ANTES DE GUARDAR O MODIFICAR MIKROTIK.
        private static string? ValidarPersona(string nombres, string apellidos, string? tipo, string? documento, string? telefono, string? correo, string? postal, bool obligatorio)
        {
            bool Coincide(string? valor, string patron) => System.Text.RegularExpressions.Regex.IsMatch(valor ?? "", patron);
            const string nombre = @"\A\p{L}[\p{L}\p{M} '\-’]*\z";
            if (!Coincide(nombres?.Trim(), nombre) || !Coincide(apellidos?.Trim(), nombre)) return "Nombres y apellidos: solo letras, espacios, guiones y apóstrofos.";
            if (obligatorio || !string.IsNullOrWhiteSpace(tipo) || !string.IsNullOrWhiteSpace(documento))
            {
                if (string.IsNullOrWhiteSpace(tipo) || string.IsNullOrWhiteSpace(documento)) return "Seleccione el tipo e indique el número de identificación.";
                switch (tipo)
                {
                    case "Cedula":
                        if (!Coincide(documento, @"\A(?:[0-9]{11}|[0-9]{3}-[0-9]{7}-[0-9])\z")) return "La cédula debe contener 11 dígitos (000-0000000-0).";
                        break;
                    case "RNC":
                        if (!Coincide(documento, @"\A[0-9]{9}\z")) return "El RNC debe contener 9 dígitos.";
                        break;
                    case "Pasaporte":
                    case "Residencia":
                    case "Otro":
                        if (!Coincide(documento, @"\A[A-Za-z0-9][A-Za-z0-9-]{0,19}\z")) return "El documento solo admite letras, números y guiones.";
                        break;
                    default: return "Tipo de identificación no válido.";
                }
            }
            if (!string.IsNullOrWhiteSpace(telefono) && !Coincide(telefono, @"\A(?:[0-9]{10}|[0-9]{3}-[0-9]{3}-[0-9]{4})\z")) return "El celular debe contener 10 dígitos (809-555-0103).";
            if (!string.IsNullOrWhiteSpace(correo) && !Coincide(correo, @"\A[^\s@<>]+@(?:[A-Za-z0-9](?:[A-Za-z0-9-]*[A-Za-z0-9])?\.)+[A-Za-z]{2,63}\z")) return "Ingrese un correo válido, por ejemplo usuario@dominio.com.";
            if (!string.IsNullOrWhiteSpace(postal) && !Coincide(postal, @"\A[0-9]{5}\z")) return "El código postal debe contener 5 dígitos.";
            return null;
        }

        private static string? FormatearCedula(string? tipo, string? numero)
        {
            if (tipo != "Cedula" || numero == null) return numero?.Trim();
            var n = numero.Replace("-", "");
            return n.Length == 11 ? n.Substring(0, 3) + "-" + n.Substring(3, 7) + "-" + n.Substring(10) : numero;
        }
        private static string? FormatearTelefono(string? numero)
        {
            if (string.IsNullOrWhiteSpace(numero)) return null;
            var n = numero.Replace("-", "");
            return n.Length == 10 ? n.Substring(0, 3) + "-" + n.Substring(3, 3) + "-" + n.Substring(6) : numero;
        }
        private string ErrorValidacion() => ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage).FirstOrDefault(x => !string.IsNullOrWhiteSpace(x)) ?? "Revise los datos ingresados.";

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var clientes = await _context.Clientes.AsNoTracking()
                .OrderByDescending(c => c.Id).ToListAsync();
            var resumen = await (from x in _context.ConexionesClientes.AsNoTracking()
                                 join m in _context.MikroTiks on x.MikroTikId equals m.Id
                                 join p in _context.PlanesInternet on x.PlanInternetId equals p.Id
                                 select new { x.ClienteId, Zona = m.Nombre, Plan = p.Nombre })
                .ToListAsync();
            ViewData["Conexiones"] = resumen.GroupBy(x => x.ClienteId)
                    .ToDictionary(g => g.Key, g => new[] { string.Join(", ", g.Select(x => x.Zona).Distinct()), string.Join(", ", g.Select(x => x.Plan).Distinct()) });
            return View(clientes);
        }

        [HttpGet]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> ZonasDisponibles()
        {
            var zonas = await _context.MikroTiks.AsNoTracking()
                .Where(m => m.Activo)
                .OrderBy(m => m.Nombre)
                .Select(m => new { m.Id, m.Nombre, m.Zona, m.Activo })
                .ToListAsync();
            return Json(zonas);
        }

        // Solo lectura. Nunca devuelve credenciales del router.
        private async Task<List<MikroTikApiService.PoolDisponible>> ConsultarIps(int mikroTikId)
        {
            var equipo = await _context.MikroTiks.AsNoTracking()
                .SingleOrDefaultAsync(m => m.Id == mikroTikId && m.Activo && m.ControlPPPoE);
            if (equipo == null || string.IsNullOrEmpty(equipo.PasswordApiProtegida))
                throw new InvalidOperationException("Configure primero las credenciales API en Sistemas.");
            var reservadas = await _context.ConexionesClientes.AsNoTracking()
                .Where(c => c.MikroTikId == mikroTikId && c.RemoteAddressPppoe != null)
                .Select(c => c.RemoteAddressPppoe!).ToListAsync();
            _logger.LogWarning("Netix IP: destino {IP}:{Puerto}, SSL={SSL}, usuario={Usuario}", equipo.DireccionIP, equipo.PuertoAPI, equipo.UsarApiSSL, equipo.Usuario);
            var password = _protectorApi.Unprotect(equipo.PasswordApiProtegida);
            _logger.LogWarning("Netix IP: credencial descifrada correctamente.");
            var pools = await _api.ConsultarIPsDisponiblesAsync(equipo.DireccionIP, equipo.PuertoAPI,
                equipo.Usuario, password, equipo.UsarApiSSL, reservadas);
            _logger.LogWarning("Netix IP: consulta exitosa. Pools={Pools}, IP disponibles={Total}", pools.Count, pools.Sum(p => p.Direcciones.Count));
            return pools;
        }

        [HttpGet]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> IpsDisponibles(int mikroTikId)
        {
            try
            {
                var pools = await ConsultarIps(mikroTikId);
                return Json(new { pools });
            }
            catch (Exception ex)
            {
                var causa = ex.GetBaseException();
                var socket = causa as System.Net.Sockets.SocketException;
                _logger.LogWarning("Netix IP: error en MikroTik {Id}. Tipo={Tipo}. Causa={Causa}. Socket={Socket}. Consulta={Consulta}",
                    mikroTikId, ex.GetType().Name, causa.GetType().Name,
                    socket?.SocketErrorCode.ToString() ?? "No aplica",
                    ex.Message.StartsWith("Falló la consulta ", StringComparison.Ordinal) ? ex.Message : "Fuera de las consultas API");
                return StatusCode(503, new { mensaje = "No se pudieron consultar las IP. El administrador debe revisar las credenciales, conexión y permisos API en Sistemas." });
            }
        }

        private async Task<bool> IpDisponible(int mikroTikId, string? direccion)
        {
            if (string.IsNullOrWhiteSpace(direccion)) return true;
            try
            {
                var pools = await ConsultarIps(mikroTikId);
                return pools.Any(p => p.Direcciones.Contains(direccion));
            }
            catch (Exception) { return false; }
        }

        private static string NormalizarDocumento(string? valor)
        {
            return new string((valor ?? string.Empty)
                .Where(char.IsLetterOrDigit)
                .Select(char.ToUpperInvariant)
                .ToArray());
        }

        private async Task<bool> DocumentoYaRegistradoAsync(string? tipo, string? numero, int? excluirClienteId = null)
        {
            string tipoNormalizado = (tipo ?? string.Empty).Trim().ToUpperInvariant();
            string numeroNormalizado = NormalizarDocumento(numero);

            if (tipoNormalizado.Length == 0 || numeroNormalizado.Length == 0)
                return false;

            var documentos = await _context.Clientes.AsNoTracking()
                .Where(c => c.TipoDocumento != null && c.NumeroDocumento != null &&
                            (!excluirClienteId.HasValue || c.Id != excluirClienteId.Value))
                .Select(c => new { c.TipoDocumento, c.NumeroDocumento })
                .ToListAsync();

            return documentos.Any(c =>
                string.Equals(c.TipoDocumento?.Trim(), tipoNormalizado, StringComparison.OrdinalIgnoreCase) &&
                NormalizarDocumento(c.NumeroDocumento) == numeroNormalizado);
        }

        // Consultar la conexión existente para mostrarla al editar.
        // No devuelve contraseñas ni modifica el MikroTik.
        [HttpGet]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> DatosConexion(int id)
        {
            var cantidad = await _context.ConexionesClientes.CountAsync(x => x.ClienteId == id);
            if (cantidad != 1) return NotFound(new { mensaje = "No existe una conexión única. Puede editar los datos personales." });
            var conexion = await _context.ConexionesClientes
                .AsNoTracking()
                .Where(c => c.ClienteId == id)
                .Select(c => new
                {
                    c.SecretPppoe,
                    c.MikroTikId,
                    c.PlanInternetId,
                    c.RemoteAddressPppoe,
                    c.RouterCliente,
                    TienePassword = c.PasswordPppoeProtegida != null
                })
                .FirstOrDefaultAsync();

            if (conexion == null)
                return NotFound(new { mensaje = "Este cliente no tiene una conexión PPPoE registrada en Netix." });

            var f = await _context.FacturacionesClientes.AsNoTracking().SingleOrDefaultAsync(x => x.ClienteId == id);
            if (f == null) return NotFound(new { mensaje = "No existe configuración de facturación." });
            var facturacion = new System.Collections.Generic.Dictionary<string, object?>();
            facturacion["TipoFacturacion"] = f.TipoFacturacion;
            facturacion["PeriodoFacturacion"] = f.PeriodoFacturacion;
            facturacion["TipoAviso"] = f.TipoAviso;
            facturacion["DiaFacturacion"] = f.DiaFacturacion;
            facturacion["HoraFacturacion"] = f.HoraFacturacion;
            facturacion["DiaPago"] = f.DiaPago;
            facturacion["DiaRecordatorio"] = f.DiaRecordatorio;
            facturacion["HoraRecordatorio"] = f.HoraRecordatorio;
            if (User.IsInRole("Administrador")) facturacion["HoraCorte"] = f.HoraCorte;
            facturacion["Impuestos"] = f.Impuestos;
            if (User.IsInRole("Administrador")) facturacion["NotificacionesPush"] = f.NotificacionesPush;
            if (User.IsInRole("Administrador")) facturacion["CorteAutomatico"] = f.CorteAutomatico;
            if (User.IsInRole("Administrador")) facturacion["FacturacionAutomatica"] = f.FacturacionAutomatica;
            if (User.IsInRole("Administrador")) facturacion["AvisosPantalla"] = f.AvisosPantalla;
            if (User.IsInRole("Administrador")) facturacion["RecordatoriosAutomaticos"] = f.RecordatoriosAutomaticos;
            if (User.IsInRole("Administrador")) facturacion["AvisoCorte"] = f.AvisoCorte;
            if (User.IsInRole("Administrador")) facturacion["CorreoCorte"] = f.CorreoCorte;
            facturacion["CorreoFacturas"] = f.CorreoFacturas;
            facturacion["CorreoAvisos"] = f.CorreoAvisos;
            if (User.IsInRole("Administrador")) facturacion["DiaCorte"] = f.DiaCorte;
            if (User.IsInRole("Administrador")) facturacion["FacturasVencidas"] = f.FacturasVencidas;
            return Json(new
            {
                conexion.SecretPppoe,
                conexion.MikroTikId,
                conexion.PlanInternetId,
                conexion.RemoteAddressPppoe,
                conexion.RouterCliente,
                conexion.TienePassword,
                facturacion
            });
        }

        // CONTRASEÑA PPPoE: CONSULTA EXCLUSIVA DEL ADMINISTRADOR
        [HttpPost]
        [Authorize(Roles = "Administrador")]
        [ValidateAntiForgeryToken]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> PasswordGuardada(int id)
        {
            var claves = await _context.ConexionesClientes.AsNoTracking()
                .Where(x => x.ClienteId == id).Select(x => x.PasswordPppoeProtegida).Take(2).ToListAsync();
            if (claves.Count != 1 || string.IsNullOrEmpty(claves[0]))
                return NotFound(new { mensaje = "No existe una contraseña única guardada." });
            try { return Json(new { password = _protector.Unprotect(claves[0]!) }); }
            catch (System.Security.Cryptography.CryptographicException)
            { return StatusCode(409, new { mensaje = "No se pudo recuperar la contraseña protegida. Revise las claves de protección." }); }
        }

        // ESTADO ADMINISTRATIVO DEL CLIENTE
        [HttpPost]
        [Authorize(Roles = "Administrador")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CambiarEstado(int id, bool activo)
        {
            var cliente = await _context.Clientes.FindAsync(id);
            if (cliente == null) return NotFound();
            cliente.Activo = activo;
            await _context.SaveChangesAsync();
            TempData["Exito"] = "Estado administrativo actualizado. No se modificó MikroTik.";
            return RedirectToAction(nameof(Index));
        }

        // ELIMINACIÓN SIN HISTORIAL
        [HttpPost]
        [Authorize(Roles = "Administrador")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Eliminar(int id)
        {
            await using var tx = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            var cliente = await _context.Clientes.FindAsync(id);
            if (cliente == null) return NotFound();
            if (await _context.Contratos.AnyAsync(x => x.ClienteId == id) ||
                await _context.SolicitudesSoporte.AnyAsync(x => x.ClienteId == id))
            {
                TempData["Error"] = "El cliente tiene historial. Puede desactivarlo, pero no eliminarlo.";
                return RedirectToAction(nameof(Index));
            }
            _context.ConexionesClientes.RemoveRange(await _context.ConexionesClientes.Where(x => x.ClienteId == id).ToListAsync());
            _context.FacturacionesClientes.RemoveRange(await _context.FacturacionesClientes.Where(x => x.ClienteId == id).ToListAsync());
            _context.Clientes.Remove(cliente);
            try { await _context.SaveChangesAsync(); await tx.CommitAsync(); TempData["Exito"] = "Cliente eliminado de NetixDB. No se modificó MikroTik."; }
            catch (DbUpdateException) { await tx.RollbackAsync(); TempData["Error"] = "No se pudo eliminar el cliente. Puede tener registros asociados."; }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Crear(ClienteRegistroViewModel datos)
        {
            if (!User.IsInRole("Administrador"))
            {
                // No permitir que Secretaría configure suspensiones mediante POST.
                datos.CorteAutomatico = false;
                datos.AvisoCorte = false;
                datos.CorreoCorte = false;
            }

            var errorPersona = ValidarPersona(datos.Nombres, datos.Apellidos, datos.TipoDocumento, datos.NumeroDocumento, datos.Telefono, datos.Correo, datos.CodigoPostal, true);
            if (errorPersona != null) { TempData["Error"] = errorPersona; return RedirectToAction(nameof(Index)); }
            if (string.IsNullOrWhiteSpace(datos.SecretPppoe) || datos.SecretPppoe.Any(char.IsWhiteSpace) || datos.SecretPppoe.Any(char.IsControl)) { TempData["Error"] = "El usuario PPPoE no admite espacios ni caracteres de control."; return RedirectToAction(nameof(Index)); }
            datos.NumeroDocumento = FormatearCedula(datos.TipoDocumento, datos.NumeroDocumento);
            datos.Telefono = FormatearTelefono(datos.Telefono);
            if (!ModelState.IsValid)
            {
                TempData["Error"] = ErrorValidacion();
                return RedirectToAction(nameof(Index));
            }

            if (await DocumentoYaRegistradoAsync(datos.TipoDocumento, datos.NumeroDocumento))
            {
                TempData["Error"] = "Ya existe un cliente con ese tipo y número de documento. No se guardó el registro.";
                return RedirectToAction(nameof(Index));
            }

            bool mikroTikValido = await _context.MikroTiks.AnyAsync(m =>
                m.Id == datos.ZonaSeleccionada!.Value && m.Activo);
            if (!mikroTikValido)
            {
                TempData["Error"] = "El MikroTik seleccionado no existe o está inactivo.";
                return RedirectToAction(nameof(Index));
            }

            bool planValido = await _context.PlanesInternet.AnyAsync(p =>
                p.Id == datos.PlanInternet!.Value && p.Disponible);
            if (!planValido)
            {
                TempData["Error"] = "El plan seleccionado no existe o no está disponible.";
                return RedirectToAction(nameof(Index));
            }

            string usuarioPppoe = datos.SecretPppoe.Trim();
            if (string.IsNullOrWhiteSpace(usuarioPppoe))
            {
                TempData["Error"] = "Debes indicar el usuario PPPoE.";
                return RedirectToAction(nameof(Index));
            }

            bool usuarioExiste = await _context.ConexionesClientes.AnyAsync(c => c.SecretPppoe == usuarioPppoe);
            if (usuarioExiste)
            {
                TempData["Error"] = "Ese nombre de usuario PPPoE ya está registrado en Netix.";
                return RedirectToAction(nameof(Index));
            }

            // Consultar antes de iniciar la transacción; la vinculación nunca escribe en MikroTik.
            MikroTikApiService.UsuarioPPPoE? secretExistente = null;
            if (datos.VincularPppoeExistente)
            {
                if (!User.IsInRole("Administrador"))
                {
                    TempData["Error"] = "Solo un administrador puede vincular usuarios PPPoE existentes.";
                    return RedirectToAction(nameof(Index));
                }
                var router = await _context.MikroTiks.AsNoTracking()
                    .SingleOrDefaultAsync(m => m.Id == datos.ZonaSeleccionada!.Value && m.Activo && m.ControlPPPoE);
                var plan = await _context.PlanesInternet.AsNoTracking()
                    .SingleOrDefaultAsync(p => p.Id == datos.PlanInternet!.Value);
                if (router == null || string.IsNullOrWhiteSpace(router.PasswordApiProtegida) ||
                    plan == null || string.IsNullOrWhiteSpace(plan.Perfil))
                {
                    TempData["Error"] = "Router o perfil PPPoE sin configurar.";
                    return RedirectToAction(nameof(Index));
                }
                try
                {
                    var secretos = await _api.ConsultarUsuariosPPPoEAsync(
                        router.DireccionIP, router.PuertoAPI, router.Usuario,
                        _protectorApi.Unprotect(router.PasswordApiProtegida), router.UsarApiSSL);
                    var coincidencias = secretos.Where(x =>
                        string.Equals(x.Nombre, usuarioPppoe, StringComparison.Ordinal)).ToList();
                    if (coincidencias.Count != 1 ||
                        !string.Equals(coincidencias[0].Perfil, plan.Perfil, StringComparison.Ordinal))
                    {
                        TempData["Error"] = "El Secret no existe de forma única o su perfil no coincide con el plan seleccionado.";
                        return RedirectToAction(nameof(Index));
                    }
                    secretExistente = coincidencias[0];
                    if (string.IsNullOrWhiteSpace(secretExistente.IPConfigurada) ||
                        !System.Net.IPAddress.TryParse(secretExistente.IPConfigurada, out var ipVerificada) ||
                        ipVerificada.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork)
                    {
                        TempData["Error"] = "El Secret existente debe tener una IPv4 fija válida.";
                        return RedirectToAction(nameof(Index));
                    }
                    if (await _context.ConexionesClientes.AnyAsync(c =>
                        c.MikroTikId == router.Id && c.RemoteAddressPppoe == secretExistente.IPConfigurada))
                    {
                        TempData["Error"] = "La IP del Secret ya está vinculada a otro cliente en Netix.";
                        return RedirectToAction(nameof(Index));
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "No se pudo verificar el Secret existente para vinculación.");
                    TempData["Error"] = "No se pudo verificar el Secret en MikroTik. No se guardó el cliente.";
                    return RedirectToAction(nameof(Index));
                }
            }
            string passwordProtegida = _protector.Protect(datos.PasswordPppoe);

            await using var transaccion = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            try
            {
                datos.RemoteAddressPppoe = datos.RemoteAddressPppoe?.Trim();
                if (datos.VincularPppoeExistente)
                    datos.RemoteAddressPppoe = secretExistente!.IPConfigurada;
                if (string.IsNullOrWhiteSpace(datos.RemoteAddressPppoe) ||
                    (!datos.VincularPppoeExistente && !await IpDisponible(datos.ZonaSeleccionada!.Value, datos.RemoteAddressPppoe)))
                {
                    TempData["Error"] = "La IP no está disponible o no se pudo verificar. Actualice la consulta.";
                    return RedirectToAction(nameof(Index));
                }
                var cliente = new Cliente
                {
                    Nombres = datos.Nombres.Trim(),
                    Apellidos = datos.Apellidos.Trim(),
                    TipoDocumento = datos.TipoDocumento?.Trim(),
                    NumeroDocumento = datos.NumeroDocumento?.Trim(),
                    Telefono = datos.Telefono,
                    Correo = datos.Correo,
                    Direccion = datos.Direccion,
                    BarrioLocalidadDepartamento = datos.BarrioLocalidadDepartamento,
                    ProvinciaId = datos.ProvinciaId,
                    CiudadMunicipio = datos.CiudadMunicipio,
                    CodigoPostal = datos.CodigoPostal,
                    FormaContratacion = datos.FormaContratacion,
                    FechaRegistro = DateTime.UtcNow,
                    Activo = true
                };

                _context.Clientes.Add(cliente);
                await _context.SaveChangesAsync();

                var conexion = new ConexionCliente
                {
                    ClienteId = cliente.Id,
                    MikroTikId = datos.ZonaSeleccionada!.Value,
                    PlanInternetId = datos.PlanInternet!.Value,
                    SecretPppoe = usuarioPppoe,
                    PasswordPppoeProtegida = passwordProtegida,
                    RemoteAddressPppoe = datos.RemoteAddressPppoe,
                    RouterCliente = datos.RouterCliente,
                    Activa = datos.VincularPppoeExistente ? !secretExistente!.Deshabilitado : true,
                    FechaCreacion = DateTime.UtcNow
                };
                _context.ConexionesClientes.Add(conexion);

                var facturacion = new FacturacionCliente
                {
                    ClienteId = cliente.Id,
                    TipoFacturacion = datos.TipoFacturacion,
                    PeriodoFacturacion = datos.TipoFacturacion == "Prepago" ? datos.PeriodoFacturacion : "MesActual",
                    TipoAviso = datos.TipoAviso,
                    DiaFacturacion = datos.DiaFacturacion,
                    HoraFacturacion = datos.HoraFacturacion,
                    DiaPago = datos.DiaPago,
                    DiaRecordatorio = datos.DiaRecordatorio,
                    HoraRecordatorio = datos.HoraRecordatorio,
                    DiaCorte = User.IsInRole("Administrador") ? datos.DiaCorte : 8,
                    HoraCorte = User.IsInRole("Administrador") ? datos.HoraCorte : TimeSpan.FromHours(12),
                    FacturasVencidas = User.IsInRole("Administrador") ? datos.FacturasVencidas : 1,
                    Impuestos = datos.Impuestos,
                    NotificacionesPush = datos.NotificacionesPush,
                    CorteAutomatico = datos.CorteAutomatico,
                    FacturacionAutomatica = datos.FacturacionAutomatica,
                    AvisosPantalla = datos.AvisosPantalla,
                    RecordatoriosAutomaticos = datos.RecordatoriosAutomaticos,
                    AvisoCorte = datos.AvisoCorte,
                    CorreoCorte = datos.CorreoCorte,
                    CorreoFacturas = datos.CorreoFacturas,
                    CorreoAvisos = datos.CorreoAvisos
                };
                _context.FacturacionesClientes.Add(facturacion);

                await _context.SaveChangesAsync();
                if (!datos.VincularPppoeExistente)
                    await CambiarPPPoE(conexion.MikroTikId, conexion.PlanInternetId, usuarioPppoe, "Crear", datos.PasswordPppoe, datos.RemoteAddressPppoe);
                await transaccion.CommitAsync();
                TempData["Exito"] = datos.VincularPppoeExistente
                    ? "Cliente vinculado al Secret PPPoE existente. No se modificó MikroTik."
                    : "Cliente registrado en Netix y MikroTik. Usuario PPPoE inicialmente deshabilitado.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogWarning("Registro PPPoE no confirmado: {Tipo}", ex.GetType().Name);
                TempData["Error"] = "Registro no confirmado. Revise Usuarios PPPoE y Clientes antes de repetir: el router pudo haber recibido el cambio.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Editar(
            int id,
            [Bind("Nombres,Apellidos,TipoDocumento,NumeroDocumento,Telefono,Correo,Direccion,BarrioLocalidadDepartamento,ProvinciaId,CiudadMunicipio,CodigoPostal,FormaContratacion")]
            Cliente datos)
        {
            var cliente = await _context.Clientes.FindAsync(id);
            if (cliente == null)
            {
                TempData["Error"] = "El cliente no existe.";
                return RedirectToAction(nameof(Index));
            }

            var errorPersona = ValidarPersona(datos.Nombres, datos.Apellidos, datos.TipoDocumento, datos.NumeroDocumento, datos.Telefono, datos.Correo, datos.CodigoPostal, !string.IsNullOrWhiteSpace(cliente.TipoDocumento) || !string.IsNullOrWhiteSpace(cliente.NumeroDocumento));
            if (errorPersona != null) { TempData["Error"] = errorPersona; return RedirectToAction(nameof(Index)); }
            datos.NumeroDocumento = FormatearCedula(datos.TipoDocumento, datos.NumeroDocumento);
            datos.Telefono = FormatearTelefono(datos.Telefono);
            if (!ModelState.IsValid)
            {
                TempData["Error"] = ErrorValidacion();
                return RedirectToAction(nameof(Index));
            }

            if (await DocumentoYaRegistradoAsync(datos.TipoDocumento, datos.NumeroDocumento, id))
            {
                TempData["Error"] = "Ese tipo y número de documento ya pertenecen a otro cliente. No se guardaron los cambios.";
                return RedirectToAction(nameof(Index));
            }

            cliente.Nombres = datos.Nombres.Trim();
            cliente.Apellidos = datos.Apellidos.Trim();
            cliente.TipoDocumento = datos.TipoDocumento?.Trim();
            cliente.NumeroDocumento = datos.NumeroDocumento?.Trim();
            cliente.Telefono = datos.Telefono;
            cliente.Correo = datos.Correo;
            cliente.Direccion = datos.Direccion;
            cliente.BarrioLocalidadDepartamento = datos.BarrioLocalidadDepartamento;
            cliente.ProvinciaId = datos.ProvinciaId;
            cliente.CiudadMunicipio = datos.CiudadMunicipio;
            cliente.CodigoPostal = datos.CodigoPostal;
            cliente.FormaContratacion = datos.FormaContratacion;

            await _context.SaveChangesAsync();
            TempData["Exito"] = "Cliente actualizado correctamente.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [Authorize(Roles = "Administrador")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditarCompleto(int id, ClienteRegistroViewModel datos)
        {
            if (string.IsNullOrEmpty(datos.PasswordPppoe)) ModelState.Remove(nameof(datos.PasswordPppoe));
            IActionResult Error(string mensaje) { TempData["Error"] = mensaje; return RedirectToAction(nameof(Index)); }
            var errorPersona = ValidarPersona(datos.Nombres, datos.Apellidos, datos.TipoDocumento, datos.NumeroDocumento, datos.Telefono, datos.Correo, datos.CodigoPostal, false);
            if (errorPersona != null) { TempData["Error"] = errorPersona; return RedirectToAction(nameof(Index)); }
            if (string.IsNullOrWhiteSpace(datos.SecretPppoe) || datos.SecretPppoe.Any(char.IsWhiteSpace) || datos.SecretPppoe.Any(char.IsControl)) { TempData["Error"] = "El usuario PPPoE no admite espacios ni caracteres de control."; return RedirectToAction(nameof(Index)); }
            datos.NumeroDocumento = FormatearCedula(datos.TipoDocumento, datos.NumeroDocumento);
            datos.Telefono = FormatearTelefono(datos.Telefono);
            if (!ModelState.IsValid) return Error(ErrorValidacion());
            if (new int?[] { datos.DiaFacturacion, datos.DiaPago, datos.DiaRecordatorio, datos.DiaCorte }.Any(d => d.HasValue && (d.Value < 1 || d.Value > 31)) ||
                (datos.FacturasVencidas.HasValue && (datos.FacturasVencidas.Value < 1 || datos.FacturasVencidas.Value > 12)) ||
                new TimeSpan?[] { datos.HoraFacturacion, datos.HoraRecordatorio, datos.HoraCorte }.Any(h => h.HasValue && (h.Value < TimeSpan.Zero || h.Value >= TimeSpan.FromDays(1))))
                return Error("Revisa los días y horas de facturación.");
            await using var tx = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            var cliente = await _context.Clientes.FindAsync(id);
            var conexiones = await _context.ConexionesClientes.Where(x => x.ClienteId == id).ToListAsync();
            var f = await _context.FacturacionesClientes.SingleOrDefaultAsync(x => x.ClienteId == id);
            if (cliente == null || conexiones.Count != 1 || f == null) return Error("El cliente no tiene una configuración única y completa. No se guardaron cambios.");
            var conexion = conexiones[0];
            if ((!string.IsNullOrWhiteSpace(cliente.TipoDocumento) || !string.IsNullOrWhiteSpace(cliente.NumeroDocumento)) && string.IsNullOrWhiteSpace(datos.NumeroDocumento)) return Error("No se puede eliminar la identificación existente.");
            if (await DocumentoYaRegistradoAsync(datos.TipoDocumento, datos.NumeroDocumento, id)) return Error("Documento duplicado.");
            if (!await _context.MikroTiks.AnyAsync(x => x.Id == datos.ZonaSeleccionada && (x.Activo || x.Id == conexion.MikroTikId))) return Error("Zona no válida.");
            if (!await _context.PlanesInternet.AnyAsync(x => x.Id == datos.PlanInternet && (x.Disponible || x.Id == conexion.PlanInternetId))) return Error("Plan no válido.");
            var usuario = datos.SecretPppoe.Trim();
            if (string.IsNullOrWhiteSpace(usuario) || await _context.ConexionesClientes.AnyAsync(x => x.Id != conexion.Id && x.SecretPppoe == usuario)) return Error("Usuario PPPoE vacío o duplicado.");
            datos.RemoteAddressPppoe = datos.RemoteAddressPppoe?.Trim();
            if ((conexion.MikroTikId != datos.ZonaSeleccionada ||
                 !string.Equals(conexion.RemoteAddressPppoe ?? "", datos.RemoteAddressPppoe ?? "", StringComparison.Ordinal)) &&
                !await IpDisponible(datos.ZonaSeleccionada!.Value, datos.RemoteAddressPppoe))
                return Error("La IP no está disponible o no se pudo verificar. Actualice la consulta.");
            // 2. CONSERVAR IDENTIDAD Y ROUTER DEL USUARIO EXISTENTE.
            if (conexion.MikroTikId != datos.ZonaSeleccionada || conexion.SecretPppoe != usuario)
                return Error("El cambio de router o nombre PPPoE requiere una migración específica.");
            bool cambioIp = (conexion.RemoteAddressPppoe ?? "") != (datos.RemoteAddressPppoe ?? "");
            if (cambioIp && string.IsNullOrWhiteSpace(datos.RemoteAddressPppoe)) return Error("Seleccione una IP fija.");
            bool cambioRed = cambioIp || conexion.PlanInternetId != datos.PlanInternet || !string.IsNullOrEmpty(datos.PasswordPppoe);
            cliente.Nombres = datos.Nombres.Trim();
            cliente.Apellidos = datos.Apellidos.Trim();
            cliente.TipoDocumento = datos.TipoDocumento?.Trim();
            cliente.NumeroDocumento = datos.NumeroDocumento?.Trim();
            cliente.Telefono = datos.Telefono;
            cliente.Correo = datos.Correo;
            cliente.Direccion = datos.Direccion;
            cliente.BarrioLocalidadDepartamento = datos.BarrioLocalidadDepartamento;
            cliente.ProvinciaId = datos.ProvinciaId;
            cliente.CiudadMunicipio = datos.CiudadMunicipio;
            cliente.CodigoPostal = datos.CodigoPostal;
            cliente.FormaContratacion = datos.FormaContratacion;

            conexion.SecretPppoe = usuario;
            conexion.MikroTikId = datos.ZonaSeleccionada!.Value;
            conexion.PlanInternetId = datos.PlanInternet!.Value;
            conexion.RemoteAddressPppoe = datos.RemoteAddressPppoe;
            conexion.RouterCliente = datos.RouterCliente;
            if (!string.IsNullOrEmpty(datos.PasswordPppoe)) conexion.PasswordPppoeProtegida = _protector.Protect(datos.PasswordPppoe);
            f.TipoFacturacion = datos.TipoFacturacion;
            f.PeriodoFacturacion = datos.TipoFacturacion == "Prepago" ? datos.PeriodoFacturacion : "MesActual";
            f.TipoAviso = datos.TipoAviso;
            f.DiaFacturacion = datos.DiaFacturacion;
            f.HoraFacturacion = datos.HoraFacturacion;
            f.DiaPago = datos.DiaPago;
            f.DiaRecordatorio = datos.DiaRecordatorio;
            f.HoraRecordatorio = datos.HoraRecordatorio;
            f.HoraCorte = datos.HoraCorte;
            f.Impuestos = datos.Impuestos;
            f.NotificacionesPush = datos.NotificacionesPush;
            f.CorteAutomatico = datos.CorteAutomatico;
            f.FacturacionAutomatica = datos.FacturacionAutomatica;
            f.AvisosPantalla = datos.AvisosPantalla;
            f.RecordatoriosAutomaticos = datos.RecordatoriosAutomaticos;
            f.AvisoCorte = datos.AvisoCorte;
            f.CorreoCorte = datos.CorreoCorte;
            f.CorreoFacturas = datos.CorreoFacturas;
            f.CorreoAvisos = datos.CorreoAvisos;
            f.DiaCorte = datos.DiaCorte;
            f.FacturasVencidas = datos.FacturasVencidas;
            try
            {
                await _context.SaveChangesAsync();
                if (cambioRed) await CambiarPPPoE(conexion.MikroTikId, conexion.PlanInternetId, usuario, "Editar", datos.PasswordPppoe, cambioIp ? datos.RemoteAddressPppoe : null);
                await tx.CommitAsync();
            }
            catch (Exception ex)
            {
                _logger.LogWarning("Edición PPPoE no confirmada: {Tipo}", ex.GetType().Name);
                return Error("Cambios no confirmados. Compare Clientes y Usuarios PPPoE antes de repetir; el router pudo recibir el cambio.");
            }
            TempData["Exito"] = cambioRed ? "Cliente actualizado en Netix y MikroTik." : "Datos administrativos actualizados en Netix.";
            return RedirectToAction(nameof(Index));
        }
    }
}
