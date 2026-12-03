using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Netix.Migrations
{
    /// <inheritdoc />
    public partial class AgregarSolicitudesSoporte : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "SolicitudesSoporte",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ClienteId = table.Column<int>(type: "int", nullable: false),
                    ServicioId = table.Column<int>(type: "int", nullable: false),
                    OperacionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaHoraReporte = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EmpleadoRegistro = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: true),
                    CanalRecepcion = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    TipoAveria = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    EquipoAfectado = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    Prioridad = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    DescripcionProblema = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    EstadoTicket = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    TecnicoAsignado = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    DiagnosticoTecnico = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    SolucionAplicada = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    Observaciones = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    ConformidadCliente = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                    FechaInicioFalla = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaAsignacion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaVisita = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaResolucion = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FechaCierre = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SolicitudesSoporte", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SolicitudesSoporte_Clientes_ClienteId",
                        column: x => x.ClienteId,
                        principalTable: "Clientes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SolicitudesSoporte_Contratos_ServicioId",
                        column: x => x.ServicioId,
                        principalTable: "Contratos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudesSoporte_ClienteId",
                table: "SolicitudesSoporte",
                column: "ClienteId");

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudesSoporte_OperacionId",
                table: "SolicitudesSoporte",
                column: "OperacionId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudesSoporte_ServicioId",
                table: "SolicitudesSoporte",
                column: "ServicioId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SolicitudesSoporte");
        }
    }
}
