
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Net;
using System.Net.Security;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Netix.Services
{
    public class MikroTikApiService
    {
        // Información de un usuario PPPoE.
        public class UsuarioPPPoE
        {
            public string Nombre { get; set; } = "";
            public string Perfil { get; set; } = "";
            public string Servicio { get; set; } = "";
            public bool Deshabilitado { get; set; }
            public bool Conectado { get; set; }
            public string DireccionIP { get; set; } = "";
            public string IPConfigurada { get; set; } = "";
        }

        // Comprueba si el puerto API responde.
        public async Task<bool> ProbarConexionAsync(
            string direccionIP,
            int puerto = 8728)
        {
            try
            {
                using var cliente = new TcpClient();

                using var limite =
                    new CancellationTokenSource(
                        TimeSpan.FromSeconds(5));

                await cliente.ConnectAsync(
                    direccionIP,
                    puerto,
                    limite.Token);

                return cliente.Connected;
            }
            catch
            {
                return false;
            }
        }

        // IDENTIDAD Y VERSIÓN DEL ROUTER
        public async Task<(string Identidad, string Version)> ConsultarDatosRouterAsync(string ip, int puerto, string usuario, string clave, bool ssl)
        {
            using var limite = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            using var cliente = new TcpClient();
            using var flujo = await AbrirSesionAsync(cliente, ip, puerto, usuario, clave, ssl, limite.Token);
            var identidad = await EjecutarConsultaAsync(flujo, "/system/identity/print", limite.Token, "name");
            var recurso = await EjecutarConsultaAsync(flujo, "/system/resource/print", limite.Token, "version");
            if (identidad.Count != 1 || recurso.Count != 1) throw new InvalidOperationException("Respuesta incompleta.");
            var nombre = ObtenerCampo(identidad[0], "name");
            var version = ObtenerCampo(recurso[0], "version");
            if (string.IsNullOrWhiteSpace(nombre) || string.IsNullOrWhiteSpace(version)) throw new InvalidOperationException("Respuesta incompleta.");
            return (nombre, version);
        }

        // Consulta el nombre del MikroTik.
        public async Task<string> ConsultarIdentidadAsync(
            string direccionIP,
            int puerto,
            string usuario,
            string contrasena, bool usarApiSSL = false)
        {
            using var limite =
                new CancellationTokenSource(
                    TimeSpan.FromSeconds(15));

            var token = limite.Token;

            using var cliente = new TcpClient();

            using var flujo = await AbrirSesionAsync(
                cliente, direccionIP, puerto, usuario, contrasena, usarApiSSL, token);

            var registros = await EjecutarConsultaAsync(
                flujo,
                "/system/identity/print",
                token);

            if (registros.Count == 0)
            {
                throw new InvalidOperationException(
                    "El MikroTik no devolvió su identidad.");
            }

            return ObtenerCampo(
                registros[0], "name");
        }

        // Consulta los usuarios PPPoE existentes.
        // NO crea, modifica ni desconecta usuarios.
        public async Task<List<UsuarioPPPoE>>
            ConsultarUsuariosPPPoEAsync(
                string direccionIP,
                int puerto,
                string usuario,
                string contrasena, bool usarApiSSL = false)
        {
            using var limite =
                new CancellationTokenSource(
                    TimeSpan.FromSeconds(20));

            var token = limite.Token;

            using var cliente = new TcpClient();

            using var flujo = await AbrirSesionAsync(
                cliente, direccionIP, puerto, usuario, contrasena, usarApiSSL, token);

            // Leer usuarios configurados.
            var secretos = await EjecutarConsultaAsync(
                flujo,
                "/ppp/secret/print",
                token, "name,profile,service,disabled,remote-address");

            // Leer sesiones actualmente activas.
            var sesiones = await EjecutarConsultaAsync(
                flujo,
                "/ppp/active/print",
                token, "name,service,address");

            var sesionesPPPoE = sesiones
                .Where(s =>
                    ObtenerCampo(s, "service")
                    .Equals(
                        "pppoe",
                        StringComparison.OrdinalIgnoreCase))
                .ToList();

            var resultado = new List<UsuarioPPPoE>();

            foreach (var secreto in secretos)
            {
                string servicio =
                    ObtenerCampo(secreto, "service");

                // Incluir usuarios PPPoE y usuarios
                // cuyo servicio es "any".
                if (!servicio.Equals(
                        "pppoe",
                        StringComparison.OrdinalIgnoreCase)
                    &&
                    !servicio.Equals(
                        "any",
                        StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string nombre =
                    ObtenerCampo(secreto, "name");

                var sesion = sesionesPPPoE
                    .FirstOrDefault(s =>
                        ObtenerCampo(s, "name")
                        .Equals(
                            nombre,
                            StringComparison.Ordinal));

                resultado.Add(new UsuarioPPPoE
                {
                    Nombre = nombre,
                    Perfil = ObtenerCampo(
                        secreto, "profile"),
                    Servicio = servicio,
                    Deshabilitado =
                        ObtenerCampo(
                            secreto, "disabled")
                        .Equals(
                            "true",
                            StringComparison.OrdinalIgnoreCase),
                    Conectado = sesion != null,
                    IPConfigurada = ObtenerCampo(secreto, "remote-address"),
                    DireccionIP = sesion == null
                        ? ""
                        : ObtenerCampo(
                            sesion, "address")
                });
            }

            return resultado
                .OrderBy(u => u.Nombre)
                .ToList();
        }

        public class PoolDisponible
        {
            public string Nombre { get; set; } = "";
            public List<string> Direcciones { get; set; } = new();
            public bool Limitado { get; set; }
        }

        // Consulta de solo lectura; no reserva direcciones en RouterOS.
        public async Task<List<PoolDisponible>> ConsultarIPsDisponiblesAsync(
            string direccionIP, int puerto, string usuario, string contrasena,
            bool usarApiSSL, IEnumerable<string>? reservadasNetix = null,
            string? nombrePool = null)
        {
            using var limite = new CancellationTokenSource(TimeSpan.FromSeconds(45));
            var token = limite.Token;
            using var cliente = new TcpClient();
            using var flujo = await AbrirSesionAsync(
                cliente, direccionIP, puerto, usuario, contrasena, usarApiSSL, token);

            async Task<List<Dictionary<string, string>>> ConsultarConDiagnosticoAsync(string comando, string propiedades)
            {
                System.Diagnostics.Debug.WriteLine("Netix API: iniciando " + comando);
                try
                {
                    var resultado = await EjecutarConsultaAsync(flujo, comando, token, propiedades);
                    System.Diagnostics.Debug.WriteLine("Netix API: correcto " + comando);
                    return resultado;
                }
                catch (Exception ex)
                {
                    throw new InvalidOperationException("Falló la consulta " + comando + " (" + ex.GetType().Name + ").", ex);
                }
            }

            var pools = await ConsultarConDiagnosticoAsync("/ip/pool/print", "name,ranges,next-pool");
            var perfiles = await ConsultarConDiagnosticoAsync("/ppp/profile/print", "name,local-address,remote-address");
            var secretos = await ConsultarConDiagnosticoAsync("/ppp/secret/print", "local-address,remote-address,profile,service");
            var activos = await ConsultarConDiagnosticoAsync("/ppp/active/print", "address");
            var usadas = await ConsultarConDiagnosticoAsync("/ip/pool/used/print", "address");
            var interfaces = await ConsultarConDiagnosticoAsync("/ip/address/print", "address,network");
            var dhcp = await ConsultarConDiagnosticoAsync("/ip/dhcp-server/lease/print", "address,active-address");
            var servidoresDhcp = await ConsultarConDiagnosticoAsync("/ip/dhcp-server/print", "address-pool");
            var ocupadas = new HashSet<uint>();
            void Reservar(string valor)
            {
                if (ConvertirIPv4(valor.Split('/')[0], out uint ip)) ocupadas.Add(ip);
            }
            foreach (var fila in perfiles.Concat(secretos))
            {
                Reservar(ObtenerCampo(fila, "local-address"));
                Reservar(ObtenerCampo(fila, "remote-address"));
            }
            foreach (var fila in activos.Concat(usadas).Concat(interfaces).Concat(dhcp))
            {
                Reservar(ObtenerCampo(fila, "address"));
                Reservar(ObtenerCampo(fila, "active-address"));
                Reservar(ObtenerCampo(fila, "network"));
            }
            foreach (var ip in reservadasNetix ?? Array.Empty<string>()) Reservar(ip);

            // Mostrar únicamente pools referenciados por PPP, no pools DHCP.
            var nombres = new HashSet<string>(StringComparer.Ordinal);
            foreach (var fila in perfiles.Concat(secretos))
                nombres.Add(ObtenerCampo(fila, "remote-address"));
            var excluidos = new HashSet<string>(servidoresDhcp.Select(f => ObtenerCampo(f, "address-pool")), StringComparer.Ordinal);
            // Incluir los pools encadenados y excluir cadenas DHCP.
            for (int i = 0; i < pools.Count; i++)
                foreach (var p in pools)
                {
                    string n = ObtenerCampo(p, "name"), siguiente = ObtenerCampo(p, "next-pool");
                    if (siguiente.Length == 0 || siguiente == "none") continue;
                    if (nombres.Contains(n)) nombres.Add(siguiente);
                    if (excluidos.Contains(n)) excluidos.Add(siguiente);
                }
            // 1. ADMITIR EL POOL EXCLUSIVO DE NETIX PARA IP FIJAS.
            // No se requiere asociarlo a un perfil PPP ni se omiten las exclusiones DHCP.
            nombres.Add("POOL_NETIX_PPPOE");

            var resultado = new List<PoolDisponible>();
            foreach (var p in pools)
            {
                string n = ObtenerCampo(p, "name");
                if (!nombres.Contains(n) || excluidos.Contains(n) ||
                    (nombrePool != null && n != nombrePool)) continue;
                var pool = new PoolDisponible { Nombre = n };
                var vistos = new HashSet<uint>();
                int revisadas = 0;
                foreach (string rango in ObtenerCampo(p, "ranges").Split(','))
                {
                    var extremos = rango.Trim().Split('-');
                    if (extremos.Length > 2 || !ConvertirIPv4(extremos[0], out uint inicio) ||
                        !ConvertirIPv4(extremos[extremos.Length - 1], out uint fin) || fin < inicio)
                        throw new InvalidOperationException("Rango IPv4 no compatible en pool PPP.");
                    for (ulong v = inicio; v <= fin; v++)
                    {
                        token.ThrowIfCancellationRequested();
                        if (++revisadas > 262144 || pool.Direcciones.Count >= 5000)
                        { pool.Limitado = true; break; }
                        uint ip = (uint)v;
                        if (!ocupadas.Contains(ip) && vistos.Add(ip))
                            pool.Direcciones.Add(new IPAddress(new byte[] {
                                (byte)(ip >> 24), (byte)(ip >> 16), (byte)(ip >> 8), (byte)ip }).ToString());
                    }
                    if (pool.Limitado) break;
                }
                resultado.Add(pool);
            }
            System.Diagnostics.Debug.WriteLine($"Netix API: pools totales={pools.Count}, pools PPP elegibles={resultado.Count}, IP candidatas={resultado.Sum(p => p.Direcciones.Count)}");
            return resultado;
        }

        // ADMINISTRACIÓN PPPoE CON VERIFICACIÓN
        public async Task AdministrarPPPoEAsync(string direccionIP, int puerto, string usuario,
            string contrasena, bool usarApiSSL, string nombre, string accion,
            string? perfil = null, string? clave = null, string? ipFija = null)
        {
            if (string.IsNullOrWhiteSpace(nombre) || nombre.Length > 100 ||
                accion is not ("Crear" or "Editar" or "Suspender" or "Reactivar"))
                throw new ArgumentException("Operación PPPoE inválida.");
            using var limite = new CancellationTokenSource(TimeSpan.FromSeconds(45));
            var token = limite.Token;
            using var cliente = new TcpClient();
            using var flujo = await AbrirSesionAsync(cliente, direccionIP, puerto, usuario, contrasena, usarApiSSL, token);
            async Task<List<Dictionary<string, string>>> Buscar() =>
                (await EjecutarConsultaAsync(flujo, "/ppp/secret/print", token, ".id,name,service,profile,disabled,remote-address"))
                .Where(x => ObtenerCampo(x, "name") == nombre).ToList();
            async Task<List<Dictionary<string, string>>> Sesiones() =>
                (await EjecutarConsultaAsync(flujo, "/ppp/active/print", token, ".id,name,service"))
                .Where(x => ObtenerCampo(x, "name") == nombre && ObtenerCampo(x, "service") == "pppoe").ToList();
            async Task Escribir(params string[] palabras)
            {
                await EnviarComandoAsync(flujo, palabras, token);
                while (true)
                {
                    var r = await LeerRespuestaAsync(flujo, token);
                    if (r.Tipo is "!trap" or "!fatal") throw new InvalidOperationException("RouterOS rechazó la operación. Verifique el estado antes de repetirla.");
                    if (r.Tipo == "!done") return;
                }
            }
            var filas = await Buscar();
            if (accion is "Crear" or "Editar")
            {
                if (string.IsNullOrWhiteSpace(perfil) || (accion == "Crear" && string.IsNullOrWhiteSpace(clave)))
                    throw new ArgumentException("Perfil y clave inicial requeridos.");
                var perfiles = await EjecutarConsultaAsync(flujo, "/ppp/profile/print", token, "name");
                if (!perfiles.Any(x => ObtenerCampo(x, "name") == perfil)) throw new InvalidOperationException("Perfil inexistente.");
            }
            if (ipFija != null && !ConvertirIPv4(ipFija, out _)) throw new ArgumentException("IP fija inválida.");
            if (ipFija != null && (accion is "Crear" or "Editar"))
            {
                var otros = await EjecutarConsultaAsync(flujo, "/ppp/secret/print", token, "name,remote-address,local-address");
                if (otros.Any(x => ObtenerCampo(x, "name") != nombre && (ObtenerCampo(x, "remote-address") == ipFija || ObtenerCampo(x, "local-address") == ipFija)))
                    throw new InvalidOperationException("IP ocupada.");
            }
            if (accion == "Crear")
            {
                if (filas.Count != 0) throw new InvalidOperationException("El usuario ya existe.");
                var palabras = new List<string> { "/ppp/secret/add", "=name=" + nombre, "=service=pppoe", "=profile=" + perfil, "=password=" + clave, "=disabled=yes" };
                if (ipFija != null) palabras.Add("=remote-address=" + ipFija);
                await Escribir(palabras.ToArray());
            }
            else
            {
                if (filas.Count != 1 || ObtenerCampo(filas[0], "service") != "pppoe")
                    throw new InvalidOperationException("Usuario PPPoE no identificado de forma inequívoca.");
                var id = ObtenerCampo(filas[0], ".id");
                if (string.IsNullOrEmpty(id)) throw new InvalidOperationException("Identificador no disponible.");
                if (accion == "Editar")
                {
                    var palabras = new List<string> { "/ppp/secret/set", "=.id=" + id, "=profile=" + perfil };
                    if (ipFija != null) palabras.Add("=remote-address=" + ipFija);
                    if (!string.IsNullOrEmpty(clave)) palabras.Add("=password=" + clave);
                    await Escribir(palabras.ToArray());
                }
                else
                {
                    await Escribir("/ppp/secret/set", "=.id=" + id, "=disabled=" + (accion == "Suspender" ? "yes" : "no"));
                    if (accion == "Suspender")
                        foreach (var sesion in await Sesiones())
                        {
                            var sid = ObtenerCampo(sesion, ".id");
                            if (string.IsNullOrEmpty(sid)) throw new InvalidOperationException("Sesión sin identificador.");
                            await Escribir("/ppp/active/remove", "=.id=" + sid);
                        }
                }
            }
            filas = await Buscar();
            if (filas.Count != 1 || ObtenerCampo(filas[0], "service") != "pppoe") throw new InvalidOperationException("Resultado no confirmado.");
            var estado = ObtenerCampo(filas[0], "disabled");
            if ((accion is "Crear" or "Suspender") && estado != "true" && estado != "yes" ||
                accion == "Reactivar" && estado != "false" && estado != "no" ||
                (accion is "Crear" or "Editar") && ObtenerCampo(filas[0], "profile") != perfil ||
                ipFija != null && (accion is "Crear" or "Editar") && ObtenerCampo(filas[0], "remote-address") != ipFija ||
                accion == "Suspender" && (await Sesiones()).Count != 0)
                throw new InvalidOperationException("Resultado no confirmado. Consulte el router antes de repetir.");
        }

        private static bool ConvertirIPv4(string valor, out uint numero)
        {
            numero = 0;
            if (!IPAddress.TryParse(valor.Trim(), out var ip) ||
                ip.AddressFamily != AddressFamily.InterNetwork) return false;
            foreach (byte b in ip.GetAddressBytes()) numero = (numero << 8) | b;
            return true;
        }

        // Una sola ruta de conexión para todas las consultas API.
        private static async Task<Stream> AbrirSesionAsync(
            TcpClient cliente, string direccionIP, int puerto,
            string usuario, string contrasena, bool usarApiSSL,
            CancellationToken token)
        {
            string etapa = "TCP";
            Stream? flujo = null;
            try
            {
                System.Diagnostics.Debug.WriteLine("Netix API: iniciando TCP");
                await ConectarTcpAsync(cliente, direccionIP, puerto, token);
                System.Diagnostics.Debug.WriteLine("Netix API: correcto TCP");
                flujo = cliente.GetStream();
                if (usarApiSSL)
                {
                    etapa = "SSL";
                    var ssl = new SslStream(flujo, false);
                    flujo = ssl;
                    await ssl.AuthenticateAsClientAsync(new SslClientAuthenticationOptions
                    {
                        TargetHost = direccionIP.Trim()
                    }, token);
                    System.Diagnostics.Debug.WriteLine("Netix API: correcto SSL");
                }
                etapa = "autenticacion";
                System.Diagnostics.Debug.WriteLine("Netix API: iniciando autenticacion");
                await IniciarSesionAsync(flujo, usuario, contrasena, token);
                System.Diagnostics.Debug.WriteLine("Netix API: correcto autenticacion");
                return flujo;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("Netix API - ERROR REAL: " +
                    (string.IsNullOrEmpty(contrasena) ? ex.Message : ex.Message.Replace(contrasena, "[OCULTO]")));
                flujo?.Dispose();
                cliente.Dispose();
                string detalle = ex is SocketException socket
                    ? socket.SocketErrorCode.ToString() : ex.GetType().Name;
                System.Diagnostics.Debug.WriteLine("Netix API: fallo " + etapa + " (" + detalle + ")");
                throw new InvalidOperationException("Falló la consulta etapa " + etapa + " (" + detalle + ").", ex);
            }
        }

        private static async Task ConectarTcpAsync(
            TcpClient cliente, string direccionIP, int puerto, CancellationToken token)
        {
            string destino = direccionIP.Trim();
            using var limiteTcp = CancellationTokenSource.CreateLinkedTokenSource(token);
            limiteTcp.CancelAfter(TimeSpan.FromSeconds(7));
            try
            {
                if (IPAddress.TryParse(destino, out var ip))
                    await cliente.ConnectAsync(ip, puerto, limiteTcp.Token);
                else
                    await cliente.ConnectAsync(destino, puerto, limiteTcp.Token);
            }
            catch (OperationCanceledException) when (!token.IsCancellationRequested && limiteTcp.IsCancellationRequested)
            {
                throw new SocketException((int)SocketError.TimedOut);
            }
        }

        // Iniciar sesión en la API.
        private static async Task IniciarSesionAsync(
            Stream flujo,
            string usuario,
            string contrasena,
            CancellationToken token)
        {
            await EnviarComandoAsync(
                flujo,
                new[]
                {
                    "/login",
                    "=name=" + usuario,
                    "=password=" + contrasena
                },
                token);

            var respuesta =
                await LeerRespuestaAsync(flujo, token);

            if (respuesta.Tipo == "!trap" ||
                respuesta.Tipo == "!fatal")
            {
                throw new InvalidOperationException(
                    "El MikroTik rechazó el inicio de sesión. " +
                    "Motivo: " + ObtenerMotivo(respuesta.Palabras));
            }

            if (respuesta.Tipo != "!done")
            {
                throw new InvalidOperationException(
                    "Respuesta inesperada al iniciar sesión: " +
                    respuesta.Tipo);
            }
        }

        // Ejecutar comandos de consulta y leer
        // todos los registros devueltos.
        private static async Task<
            List<Dictionary<string, string>>>
            EjecutarConsultaAsync(
                Stream flujo,
                string comando,
                CancellationToken token, string? propiedades = null)
        {
            await EnviarComandoAsync(
                flujo,
                propiedades == null ? new[] { comando } : new[] { comando, "=.proplist=" + propiedades },
                token);

            var registros =
                new List<Dictionary<string, string>>();

            while (true)
            {
                var respuesta =
                    await LeerRespuestaAsync(flujo, token);

                if (respuesta.Tipo == "!trap" ||
                    respuesta.Tipo == "!fatal")
                {
                    throw new InvalidOperationException(
                        "El MikroTik rechazó la consulta. " +
                        "Motivo: " +
                        ObtenerMotivo(respuesta.Palabras));
                }

                if (respuesta.Tipo == "!re")
                {
                    var campos =
                        new Dictionary<string, string>(
                            StringComparer.OrdinalIgnoreCase);

                    foreach (string palabra in respuesta.Palabras)
                    {
                        if (!palabra.StartsWith("="))
                            continue;

                        int separador =
                            palabra.IndexOf('=', 1);

                        if (separador < 0)
                            continue;

                        string clave =
                            palabra.Substring(
                                1, separador - 1);

                        string valor =
                            palabra.Substring(
                                separador + 1);

                        campos[clave] = valor;
                    }

                    registros.Add(campos);
                }

                if (respuesta.Tipo == "!done")
                    break;
            }

            return registros;
        }

        private static string ObtenerCampo(
            Dictionary<string, string> campos,
            string nombre)
        {
            return campos.TryGetValue(
                nombre, out string? valor)
                ? valor
                : "";
        }

        private static string ObtenerMotivo(
            List<string> palabras)
        {
            foreach (string palabra in palabras)
            {
                if (palabra.StartsWith(
                    "=message=",
                    StringComparison.Ordinal))
                {
                    return palabra.Substring(9);
                }
            }

            return "Motivo no especificado";
        }

        // Enviar un comando mediante el protocolo API.
        private static async Task EnviarComandoAsync(
            Stream flujo,
            string[] palabras,
            CancellationToken token)
        {
            using var memoria = new MemoryStream();

            foreach (string palabra in palabras)
            {
                byte[] datos =
                    Encoding.UTF8.GetBytes(palabra);

                EscribirLongitud(
                    memoria, datos.Length);

                memoria.Write(
                    datos, 0, datos.Length);
            }

            // Final del comando.
            memoria.WriteByte(0);

            await flujo.WriteAsync(
                memoria.ToArray(), token);

            await flujo.FlushAsync(token);
        }

        private static void EscribirLongitud(
            Stream flujo,
            int longitud)
        {
            if (longitud < 0x80)
            {
                flujo.WriteByte((byte)longitud);
            }
            else if (longitud < 0x4000)
            {
                flujo.WriteByte(
                    (byte)((longitud >> 8) | 0x80));

                flujo.WriteByte(
                    (byte)longitud);
            }
            else if (longitud < 0x200000)
            {
                flujo.WriteByte(
                    (byte)((longitud >> 16) | 0xC0));

                flujo.WriteByte(
                    (byte)(longitud >> 8));

                flujo.WriteByte(
                    (byte)longitud);
            }
            else if (longitud < 0x10000000)
            {
                flujo.WriteByte(
                    (byte)((longitud >> 24) | 0xE0));

                flujo.WriteByte(
                    (byte)(longitud >> 16));

                flujo.WriteByte(
                    (byte)(longitud >> 8));

                flujo.WriteByte(
                    (byte)longitud);
            }
            else
            {
                throw new InvalidOperationException(
                    "Longitud API demasiado grande.");
            }
        }

        // Leer una respuesta API completa.
        private static async Task<
            (string Tipo, List<string> Palabras)>
            LeerRespuestaAsync(
                Stream flujo,
                CancellationToken token)
        {
            var palabras = new List<string>();

            while (true)
            {
                int longitud =
                    await LeerLongitudAsync(flujo, token);

                if (longitud == 0)
                    break;

                if (longitud > 1024 * 1024)
                {
                    throw new InvalidOperationException(
                        "Respuesta API demasiado grande.");
                }

                byte[] datos = new byte[longitud];

                await flujo.ReadExactlyAsync(
                    datos, token);

                palabras.Add(
                    Encoding.UTF8.GetString(datos));
            }

            string tipo = palabras.Count > 0
                ? palabras[0]
                : "";

            return (tipo, palabras);
        }

        private static async Task<int> LeerLongitudAsync(
            Stream flujo,
            CancellationToken token)
        {
            byte[] primero = new byte[1];

            await flujo.ReadExactlyAsync(
                primero, token);

            int valor = primero[0];

            if ((valor & 0x80) == 0)
                return valor;

            int adicionales;
            uint longitud;

            if ((valor & 0xC0) == 0x80)
            {
                adicionales = 1;
                longitud = (uint)(valor & 0x3F);
            }
            else if ((valor & 0xE0) == 0xC0)
            {
                adicionales = 2;
                longitud = (uint)(valor & 0x1F);
            }
            else if ((valor & 0xF0) == 0xE0)
            {
                adicionales = 3;
                longitud = (uint)(valor & 0x0F);
            }
            else
            {
                throw new InvalidOperationException(
                    "Longitud API no compatible.");
            }

            byte[] resto = new byte[adicionales];

            await flujo.ReadExactlyAsync(
                resto, token);

            foreach (byte b in resto)
            {
                longitud = (longitud << 8) | b;
            }

            if (longitud > int.MaxValue)
            {
                throw new InvalidOperationException(
                    "Respuesta API demasiado grande.");
            }

            return (int)longitud;
        }
    }
}
