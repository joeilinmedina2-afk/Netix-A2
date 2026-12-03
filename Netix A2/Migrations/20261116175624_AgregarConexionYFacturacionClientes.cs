using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Netix.Migrations
{
    /// <inheritdoc />
    public partial class AgregarConexionYFacturacionClientes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CiudadMunicipio",
                table: "Clientes",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CodigoPostal",
                table: "Clientes",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FormaContratacion",
                table: "Clientes",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ProvinciaId",
                table: "Clientes",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "FacturacionesClientes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ClienteId = table.Column<int>(type: "int", nullable: false),
                    TipoFacturacion = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    TipoAviso = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    DiaFacturacion = table.Column<int>(type: "int", nullable: true),
                    HoraFacturacion = table.Column<TimeSpan>(type: "time", nullable: true),
                    DiaPago = table.Column<int>(type: "int", nullable: true),
                    DiaRecordatorio = table.Column<int>(type: "int", nullable: true),
                    HoraRecordatorio = table.Column<TimeSpan>(type: "time", nullable: true),
                    DiaCorte = table.Column<int>(type: "int", nullable: true),
                    HoraCorte = table.Column<TimeSpan>(type: "time", nullable: true),
                    FacturasVencidas = table.Column<int>(type: "int", nullable: true),
                    Impuestos = table.Column<decimal>(type: "decimal(5,2)", nullable: false),
                    NotificacionesPush = table.Column<bool>(type: "bit", nullable: false),
                    CorteAutomatico = table.Column<bool>(type: "bit", nullable: false),
                    FacturacionAutomatica = table.Column<bool>(type: "bit", nullable: false),
                    AvisosPantalla = table.Column<bool>(type: "bit", nullable: false),
                    RecordatoriosAutomaticos = table.Column<bool>(type: "bit", nullable: false),
                    AvisoCorte = table.Column<bool>(type: "bit", nullable: false),
                    CorreoCorte = table.Column<bool>(type: "bit", nullable: false),
                    CorreoFacturas = table.Column<bool>(type: "bit", nullable: false),
                    CorreoAvisos = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FacturacionesClientes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FacturacionesClientes_Clientes_ClienteId",
                        column: x => x.ClienteId,
                        principalTable: "Clientes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MikroTiks",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nombre = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DireccionIP = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IPRespaldo = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Usuario = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    PuertoAPI = table.Column<int>(type: "int", nullable: false),
                    UsarApiSSL = table.Column<bool>(type: "bit", nullable: false),
                    InterfazLAN = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    RangosIP = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    VersionRouterOS = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Zona = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Comentarios = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ControlPPPoE = table.Column<bool>(type: "bit", nullable: false),
                    ControlSimpleQueue = table.Column<bool>(type: "bit", nullable: false),
                    ControlHotSpot = table.Column<bool>(type: "bit", nullable: false),
                    ControlDHCP = table.Column<bool>(type: "bit", nullable: false),
                    HabilitarIPv6 = table.Column<bool>(type: "bit", nullable: false),
                    TipoFacturacion = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DiaGeneracionFactura = table.Column<int>(type: "int", nullable: false),
                    DiaPago = table.Column<int>(type: "int", nullable: false),
                    DiaRecordatorio = table.Column<int>(type: "int", nullable: false),
                    DiaCorte = table.Column<int>(type: "int", nullable: false),
                    FacturasVencidasParaCorte = table.Column<int>(type: "int", nullable: false),
                    PorcentajeImpuesto = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    GenerarFacturasAutomaticamente = table.Column<bool>(type: "bit", nullable: false),
                    RealizarCortesAutomaticamente = table.Column<bool>(type: "bit", nullable: false),
                    EnviarRecordatorios = table.Column<bool>(type: "bit", nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false),
                    UltimaConexion = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MikroTiks", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PlanesInternet",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nombre = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Precio = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Perfil = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    VelocidadBajada = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    VelocidadSubida = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    AddressList = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Dhcpv6Pool = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    FolioInterno = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Reuso = table.Column<int>(type: "int", nullable: false),
                    UsarReglasNetix = table.Column<bool>(type: "bit", nullable: false),
                    LimitSubida = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    LimitBajada = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    BurstLimitSubida = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    BurstLimitBajada = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    BurstThresholdSubida = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    BurstThresholdBajada = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    BurstTimeSubida = table.Column<int>(type: "int", nullable: false),
                    BurstTimeBajada = table.Column<int>(type: "int", nullable: false),
                    QueueTypeSubida = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    QueueTypeBajada = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Parent = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    PrioridadBajada = table.Column<int>(type: "int", nullable: false),
                    Disponible = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PlanesInternet", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ConexionesClientes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ClienteId = table.Column<int>(type: "int", nullable: false),
                    MikroTikId = table.Column<int>(type: "int", nullable: false),
                    PlanInternetId = table.Column<int>(type: "int", nullable: false),
                    SecretPppoe = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    PasswordPppoeProtegida = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RemoteAddressPppoe = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    RouterCliente = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Activa = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConexionesClientes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ConexionesClientes_Clientes_ClienteId",
                        column: x => x.ClienteId,
                        principalTable: "Clientes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ConexionesClientes_MikroTiks_MikroTikId",
                        column: x => x.MikroTikId,
                        principalTable: "MikroTiks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ConexionesClientes_PlanesInternet_PlanInternetId",
                        column: x => x.PlanInternetId,
                        principalTable: "PlanesInternet",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ConexionesClientes_ClienteId",
                table: "ConexionesClientes",
                column: "ClienteId");

            migrationBuilder.CreateIndex(
                name: "IX_ConexionesClientes_MikroTikId",
                table: "ConexionesClientes",
                column: "MikroTikId");

            migrationBuilder.CreateIndex(
                name: "IX_ConexionesClientes_PlanInternetId",
                table: "ConexionesClientes",
                column: "PlanInternetId");

            migrationBuilder.CreateIndex(
                name: "IX_FacturacionesClientes_ClienteId",
                table: "FacturacionesClientes",
                column: "ClienteId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ConexionesClientes");

            migrationBuilder.DropTable(
                name: "FacturacionesClientes");

            migrationBuilder.DropTable(
                name: "MikroTiks");

            migrationBuilder.DropTable(
                name: "PlanesInternet");

            migrationBuilder.DropColumn(
                name: "CiudadMunicipio",
                table: "Clientes");

            migrationBuilder.DropColumn(
                name: "CodigoPostal",
                table: "Clientes");

            migrationBuilder.DropColumn(
                name: "FormaContratacion",
                table: "Clientes");

            migrationBuilder.DropColumn(
                name: "ProvinciaId",
                table: "Clientes");
        }
    }
}
