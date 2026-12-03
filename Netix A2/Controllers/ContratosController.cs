
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using Netix.Data;
using Netix.Models;
using Netix.Services;

namespace Netix.Controllers;

[Authorize(Roles = "Administrador,Secretaria")]
public class ContratosController : Controller
{
    private readonly NetixDbContext db;

    public ContratosController(NetixDbContext db)
    {
        this.db = db;
    }

    // 1. LISTADO DE CONTRATOS

    [HttpGet]
    public async Task<IActionResult> Index(bool historial = false)
    {
        ViewBag.Historial = historial || !User.IsInRole("Administrador");
        ViewBag.Empresa = await db.Empresas
            .AsNoTracking()
            .SingleOrDefaultAsync();

        ViewBag.Clientes = await db.Clientes
            .AsNoTracking()
            .Where(c => c.Activo)
            .OrderBy(c => c.Nombres)
            .ThenBy(c => c.Apellidos)
            .ToListAsync();

        var contratos = await db.Contratos
            .AsNoTracking()
            .OrderByDescending(c => c.Id)
            .ToListAsync();

        return View("~/Views/Contratos/Index.cshtml", contratos);
    }

    // 2. REGISTRO DE CONTRATOS

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Crear(
        int clienteId)
    {
        // 2.1. GENERACIÓN AUTOMÁTICA CON DATOS REGISTRADOS
        if (!ModelState.IsValid || clienteId <= 0)
            return ErrorRegistro("Seleccione un cliente válido.");
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var titular = await db.Clientes.AsNoTracking().SingleOrDefaultAsync(x => x.Id == clienteId && x.Activo);
        if (titular == null) return ErrorRegistro("Seleccione un cliente activo.");
        var errorIdentificacion = IdentificacionContrato.Error(titular.TipoDocumento, titular.NumeroDocumento);
        if (errorIdentificacion != null) return ErrorRegistro(errorIdentificacion);
        var conexiones = await db.ConexionesClientes.AsNoTracking()
            .Where(x => x.ClienteId == clienteId && x.Activa).ToListAsync();
        if (conexiones.Count != 1)
            return ErrorRegistro("El cliente debe tener una única conexión activa registrada.");
        var config = await db.FacturacionesClientes.AsNoTracking()
            .SingleOrDefaultAsync(x => x.ClienteId == clienteId);
        var router = await db.MikroTiks.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == conexiones[0].MikroTikId && x.Activo);
        if (router == null)
            return ErrorRegistro("El cliente no tiene un router activo registrado.");
        var existente = await db.Contratos.AsNoTracking()
            .Where(x => x.ClienteId == clienteId && (x.EstadoRegistro == "Activo" || x.EstadoRegistro == "Pendiente"))
            .OrderByDescending(x => x.Id).FirstOrDefaultAsync();
        if (existente != null)
            return RedirectToAction(nameof(Detalle), new { id = existente.Id });
        var dia = config?.DiaPago ?? router.DiaPago;
        var corte = config?.DiaCorte ?? router.DiaCorte;
        if (dia < 1 || dia > 31 || corte < dia || corte > 31)
            return ErrorRegistro("Revise los días de pago y corte registrados antes de generar el contrato.");
        var c = new Contrato
        {
            ClienteId = clienteId,
            PlanInternetId = conexiones[0].PlanInternetId,
            TipoServicio = "Residencial",
            FormaPago = "Otro",
            DuracionContrato = "Indefinido",
            FechaInicioVigencia = FechaNetix.Hoy,
            FechaActivacion = FechaNetix.Hoy,
            DiaPago = dia,
            DiasGracia = corte >= dia && corte <= 31 ? Math.Max(0, corte - dia - 1) : 0,
            CostoInstalacion = 0,
            CostoReconexion = 0,
            AplicaItbis = true,
            AplicaCdt = true,
            AplicaIsc = true,
            PoliticaSuspension = "RevisionManual",
            ObligacionesEmpresa = "La empresa se compromete a prestar el servicio de Internet conforme al plan contratado, informar las condiciones del servicio, ofrecer canales de atención y soporte técnico, comunicar las interrupciones programadas cuando corresponda y atender las reclamaciones del cliente conforme a las condiciones contractuales y la normativa aplicable.",
            ObligacionesCliente = "El cliente se compromete a pagar las facturas en los plazos acordados, proporcionar información correcta, utilizar el servicio de manera lícita, cuidar los equipos entregados por la empresa y comunicar oportunamente cualquier avería o inconveniente relacionado con el servicio.",
            PoliticaDatos = "La empresa tratará los datos personales proporcionados por el cliente para gestionar la contratación, instalación, prestación, facturación y soporte del servicio de Internet, así como para cumplir las obligaciones legales aplicables. El tratamiento de la información se realizará conforme a la normativa vigente y a la política de privacidad de la empresa, que deberá informar sobre las finalidades, los destinatarios y los derechos del titular de los datos.",
        };

        NormalizarTextos(c);

        if (!ModelState.IsValid)
        {
            var errores = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .Where(m => !string.IsNullOrWhiteSpace(m))
                .Distinct();

            return ErrorRegistro(
                "Revise los campos del contrato. " +
                string.Join(" ", errores));
        }

        var empresa = await db.Empresas
            .AsNoTracking()
            .SingleOrDefaultAsync();

        var cliente = await db.Clientes
            .AsNoTracking()
            .SingleOrDefaultAsync(x =>
                x.Id == c.ClienteId && x.Activo);

        var plan = await db.PlanesInternet
            .AsNoTracking()
            .SingleOrDefaultAsync(x =>
                x.Id == c.PlanInternetId && x.Disponible);

        if (empresa == null)
            return ErrorRegistro(
                "Debe configurar los datos de la empresa.");

        if (cliente == null)
            return ErrorRegistro(
                "Seleccione un cliente activo.");

        if (plan == null)
            return ErrorRegistro(
                "Seleccione un plan de Internet disponible.");

        var hoy = FechaNetix.Hoy;

        // 3. VALIDACIONES

        if (string.IsNullOrWhiteSpace(empresa.NombreComercial) ||
            string.IsNullOrWhiteSpace(empresa.RazonSocial) ||
            string.IsNullOrWhiteSpace(empresa.Rnc) ||
            string.IsNullOrWhiteSpace(empresa.Direccion) ||
            string.IsNullOrWhiteSpace(empresa.RepresentanteLegal))
        {
            return ErrorRegistro(
                "Complete los datos obligatorios de la empresa.");
        }

        if (string.IsNullOrWhiteSpace(cliente.Nombres) ||
            string.IsNullOrWhiteSpace(cliente.Apellidos))
        {
            return ErrorRegistro(
                "El cliente debe tener nombres y apellidos.");
        }

        if (c.TipoServicio is not
            ("Residencial" or "Comercial" or "Empresarial"))
        {
            return ErrorRegistro(
                "Seleccione un tipo de servicio válido.");
        }

        if (!c.FechaInicioVigencia.HasValue ||
            c.FechaInicioVigencia.Value < hoy)
        {
            return ErrorRegistro(
                "La fecha de inicio no puede ser anterior a hoy.");
        }

        if (!c.FechaActivacion.HasValue ||
            c.FechaActivacion.Value < c.FechaInicioVigencia.Value)
        {
            return ErrorRegistro(
                "La activación no puede ser anterior al inicio del contrato.");
        }

        if (c.DuracionContrato is not
            ("Indefinido" or "6" or "12" or "24"))
        {
            return ErrorRegistro(
                "Seleccione una duración válida.");
        }

        if ((c.FechaFirmaCliente.HasValue &&
             c.FechaFirmaCliente.Value != hoy) ||
            (c.FechaFirmaEmpresa.HasValue &&
             c.FechaFirmaEmpresa.Value != hoy))
        {
            return ErrorRegistro(
                "Las firmas registradas deben corresponder al día actual.");
        }

        if (c.FechaFirmaCliente.HasValue &&
            string.IsNullOrWhiteSpace(c.NombreFirmanteCliente))
        {
            return ErrorRegistro(
                "Indique el nombre del firmante del cliente.");
        }

        if (c.DiaPago < 1 || c.DiaPago > 31)
        {
            return ErrorRegistro(
                "El día de pago debe estar entre 1 y 31.");
        }

        if (c.FormaPago is not
            ("Efectivo" or "Transferencia" or
             "Deposito" or "Tarjeta" or "Otro"))
        {
            return ErrorRegistro(
                "Seleccione una forma de pago válida.");
        }

        if (plan.Precio < 0 ||
            plan.Precio > 9999999999999999.99m ||
            c.CostoInstalacion < 0 ||
            c.CostoReconexion < 0)
        {
            return ErrorRegistro(
                "Los importes del contrato no son válidos.");
        }

        if (decimal.Round(c.CostoInstalacion, 2) != c.CostoInstalacion ||
            decimal.Round(c.CostoReconexion, 2) != c.CostoReconexion)
        {
            return ErrorRegistro(
                "Los importes deben tener un máximo de dos decimales.");
        }

        var tipoDocumento =
            ValidacionesNetix.Normalizar(cliente.TipoDocumento);

        if ((tipoDocumento.Equals(
                "Cedula", StringComparison.OrdinalIgnoreCase) ||
             tipoDocumento.Equals(
                "Cédula", StringComparison.OrdinalIgnoreCase)) &&
            !ValidacionesNetix.Cedula(cliente.NumeroDocumento))
        {
            return ErrorRegistro(
                "Corrija la cédula del cliente en el módulo Clientes.");
        }

        if ((!string.IsNullOrWhiteSpace(cliente.Telefono) ||
             c.EnviarWhatsApp || c.EnviarSms) &&
            !ValidacionesNetix.TelefonoDominicano(cliente.Telefono))
        {
            return ErrorRegistro(
                "El cliente debe tener un teléfono dominicano válido.");
        }

        if (c.EnviarCorreo ||
            !string.IsNullOrWhiteSpace(cliente.Correo))
        {
            if (string.IsNullOrWhiteSpace(cliente.Correo) ||
                !new EmailAddressAttribute().IsValid(cliente.Correo))
            {
                return ErrorRegistro(
                    "Corrija el correo electrónico del cliente.");
            }
        }

        // 4. FECHAS Y ESTADO DEL CONTRATO

        c.FechaCreacionUtc = DateTime.UtcNow;
        c.FechaContrato = hoy;

        int meses = c.DuracionContrato == "Indefinido"
            ? 0
            : int.Parse(c.DuracionContrato);

        try
        {
            c.FechaVencimiento = FechaNetix.Vencimiento(
                c.FechaInicioVigencia.Value, meses);
        }
        catch (ArgumentOutOfRangeException)
        {
            return ErrorRegistro(
                "La fecha de vencimiento está fuera del rango permitido.");
        }

        c.EstadoRegistro = "Pendiente";

        // 5. DATOS HISTÓRICOS DE LA EMPRESA

        c.EmpresaNombre = empresa.NombreComercial;
        c.EmpresaRazonSocial = empresa.RazonSocial;
        c.EmpresaRnc = empresa.Rnc;
        c.EmpresaTelefono = empresa.Telefono;
        c.EmpresaCorreo = empresa.Correo;
        c.EmpresaDireccion = empresa.Direccion;
        c.NombreRepresentante = empresa.RepresentanteLegal;

        // 6. DATOS HISTÓRICOS DEL CLIENTE

        c.ClienteNombres = cliente.Nombres;
        c.ClienteApellidos = cliente.Apellidos;
        c.ClienteTipoDocumento = cliente.TipoDocumento ?? "";
        c.ClienteDocumento = cliente.NumeroDocumento ?? "";
        c.ClienteTelefono = cliente.Telefono ?? "";
        c.ClienteCorreo = cliente.Correo ?? "";
        c.ClienteDireccion = cliente.Direccion ?? "";
        c.NombreFirmanteCliente = (cliente.Nombres + " " + cliente.Apellidos).Trim();

        // 7. DATOS HISTÓRICOS DEL PLAN

        c.PlanNombre = plan.Nombre;
        c.Mensualidad = plan.Precio;
        c.VelocidadDescarga = plan.VelocidadBajada;
        c.VelocidadSubida = plan.VelocidadSubida;

        // 8. GUARDADO DEL CONTRATO

        db.Contratos.Add(c);

        try
        {
            await db.SaveChangesAsync();
            await tx.CommitAsync();
        }
        catch (DbUpdateException)
        {
            return ErrorRegistro(
                "No se pudo guardar el contrato. " +
                "Compruebe los datos e inténtelo nuevamente.");
        }

        TempData["Exito"] =
            "Contrato registrado correctamente: " +
            c.NumeroContrato;

        return RedirectToAction(nameof(Detalle), new { id = c.Id });
    }

    // 9. CONSULTA INDIVIDUAL

    [HttpGet]
    public async Task<IActionResult> Detalle(int id)
    {
        var contrato = await db.Contratos
            .AsNoTracking()
            .SingleOrDefaultAsync(c => c.Id == id);

        if (contrato == null)
            return NotFound("El contrato solicitado no existe.");

        return View(
            "~/Views/Contratos/Detalle.cshtml", contrato);
    }

    // 10. ELIMINACIÓN SEGURA DE CONTRATOS PENDIENTES O FINALIZADOS
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Administrador")]
    public async Task<IActionResult> Eliminar(int id)
    {
        IActionResult Volver(string clave, string mensaje)
        {
            TempData[clave] = mensaje;
            return RedirectToAction(nameof(Index), new { historial = true });
        }

        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var contrato = await db.Contratos.SingleOrDefaultAsync(x => x.Id == id);
        if (contrato == null)
            return Volver("Error", "El contrato no existe.");
        if (contrato.EstadoRegistro != "Pendiente" && contrato.EstadoRegistro != "Finalizado")
            return Volver("Error", "No se puede eliminar un contrato en estado " + contrato.EstadoRegistro + ".");
        if (contrato.EstadoRegistro == "Pendiente" && contrato.FechaActivacion != null)
            return Volver("Error", "El contrato pendiente tiene una activación registrada. Finalícelo antes de eliminarlo.");
        if (contrato.FechaFirmaCliente != null || contrato.FechaFirmaEmpresa != null)
            return Volver("Error", "No se puede eliminar: el contrato tiene una fecha de firma registrada.");
        if (await db.Facturas.AnyAsync(x => x.ContratoId == id) ||
            await db.ConceptosFactura.AnyAsync(x => x.ContratoId == id) ||
            await db.SuspensionesServicio.AnyAsync(x => x.ContratoId == id) ||
            await db.SolicitudesSoporte.AnyAsync(x => x.ServicioId == id))
            return Volver("Error", "El contrato tiene operaciones asociadas y no puede eliminarse.");

        db.Contratos.Remove(contrato);
        try
        {
            await db.SaveChangesAsync();
            await tx.CommitAsync();
        }
        catch (DbUpdateException)
        {
            return Volver("Error", "No se pudo eliminar el contrato. Puede tener operaciones asociadas.");
        }
        return Volver("Exito", "Contrato eliminado. Los datos del cliente y su conexión se conservaron.");
    }

    // 11. FUNCIONES AUXILIARES

    private IActionResult ErrorRegistro(string mensaje)
    {
        TempData["Error"] = mensaje;

        return RedirectToAction(nameof(Index));
    }

    private void NormalizarTextos(Contrato contrato)
    {
        var propiedades = typeof(Contrato)
            .GetProperties()
            .Where(p =>
                p.PropertyType == typeof(string) &&
                p.CanWrite);

        foreach (var propiedad in propiedades)
        {
            var valor = propiedad.GetValue(contrato) as string;

            propiedad.SetValue(
                contrato, valor?.Trim() ?? "");

            if (valor == null)
            {
                ModelState.Remove(propiedad.Name);
                ModelState.Remove("c." + propiedad.Name);
            }
        }
    }
}
