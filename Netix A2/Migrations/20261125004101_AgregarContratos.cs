using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Netix.Migrations
{
    /// <inheritdoc />
    public partial class AgregarContratos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Contratos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ClienteId = table.Column<int>(type: "int", nullable: false),
                    PlanInternetId = table.Column<int>(type: "int", nullable: false),
                    FechaCreacionUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaContrato = table.Column<DateOnly>(type: "date", nullable: false),
                    FechaVencimiento = table.Column<DateOnly>(type: "date", nullable: true),
                    EmpresaNombre = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    EmpresaRnc = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    EmpresaTelefono = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    EmpresaCorreo = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    EmpresaDireccion = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    ClienteNombres = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    ClienteApellidos = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    ClienteTipoDocumento = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    ClienteDocumento = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    ClienteTelefono = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    ClienteCorreo = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    ClienteDireccion = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    TipoServicio = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    VelocidadDescarga = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    VelocidadSubida = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    Mensualidad = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CostoInstalacion = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    FechaActivacion = table.Column<DateOnly>(type: "date", nullable: true),
                    FormaPago = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    TipoEquipo = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    MarcaEquipo = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    ModeloEquipo = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    NumeroSerieEquipo = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    PropiedadEquipo = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    EstadoEquipo = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    ObservacionesEquipo = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    FechaInicioVigencia = table.Column<DateOnly>(type: "date", nullable: true),
                    DuracionContrato = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    RenovacionContrato = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    AvisoCancelacionDias = table.Column<int>(type: "int", nullable: false),
                    CondicionesCancelacion = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    DiaPago = table.Column<int>(type: "int", nullable: false),
                    DiasGracia = table.Column<int>(type: "int", nullable: false),
                    AvisoVencimientoDias = table.Column<int>(type: "int", nullable: false),
                    CostoReconexion = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    PoliticaSuspension = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    MedioNotificacion = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    CondicionesPago = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    ObligacionesEmpresa = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    ObligacionesCliente = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    CondicionesServicio = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    SoporteTecnico = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    PoliticaDatos = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    AceptaPoliticaDatos = table.Column<bool>(type: "bit", nullable: false),
                    NombreFirmanteCliente = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    FechaFirmaCliente = table.Column<DateOnly>(type: "date", nullable: true),
                    NombreRepresentante = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    FechaFirmaEmpresa = table.Column<DateOnly>(type: "date", nullable: true),
                    LugarFirma = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    AceptaCondiciones = table.Column<bool>(type: "bit", nullable: false),
                    Observaciones = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    EstadoRegistro = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    EmpresaRazonSocial = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    PlanNombre = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    EnviarCorreo = table.Column<bool>(type: "bit", nullable: false),
                    EnviarWhatsApp = table.Column<bool>(type: "bit", nullable: false),
                    EnviarSms = table.Column<bool>(type: "bit", nullable: false),
                    AplicaItbis = table.Column<bool>(type: "bit", nullable: false),
                    AplicaCdt = table.Column<bool>(type: "bit", nullable: false),
                    AplicaIsc = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Contratos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Contratos_Clientes_ClienteId",
                        column: x => x.ClienteId,
                        principalTable: "Clientes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Contratos_PlanesInternet_PlanInternetId",
                        column: x => x.PlanInternetId,
                        principalTable: "PlanesInternet",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Contratos_ClienteId",
                table: "Contratos",
                column: "ClienteId");

            migrationBuilder.CreateIndex(
                name: "IX_Contratos_PlanInternetId",
                table: "Contratos",
                column: "PlanInternetId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Contratos");
        }
    }
}
