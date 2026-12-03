using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Netix.Migrations
{
    /// <inheritdoc />
    public partial class AgregarFacturas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Facturas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ContratoId = table.Column<int>(type: "int", nullable: false),
                    Periodo = table.Column<DateOnly>(type: "date", nullable: false),
                    FechaEmision = table.Column<DateOnly>(type: "date", nullable: false),
                    FechaVencimiento = table.Column<DateOnly>(type: "date", nullable: false),
                    FechaCreacionUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FechaPago = table.Column<DateOnly>(type: "date", nullable: true),
                    EmpresaNombre = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    EmpresaRazonSocial = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    EmpresaRnc = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    EmpresaDireccion = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    EmpresaTelefono = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    EmpresaCorreo = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    ClienteNombres = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    ClienteApellidos = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    ClienteTipoDocumento = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    ClienteDocumento = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    ClienteDireccion = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    ClienteTelefono = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    ClienteCorreo = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    PlanNombre = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    CodigoServicio = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    ZonaServidor = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    Subtotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Itbis = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Cdt = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Isc = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    AjusteRedondeo = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Total = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    SaldoPendiente = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    AplicaItbis = table.Column<bool>(type: "bit", nullable: false),
                    AplicaCdt = table.Column<bool>(type: "bit", nullable: false),
                    AplicaIsc = table.Column<bool>(type: "bit", nullable: false),
                    TasaItbis = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    TasaCdt = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    TasaIsc = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    Anulada = table.Column<bool>(type: "bit", nullable: false),
                    FechaAnulacionUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    MotivoAnulacion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    UsuarioEmision = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    UsuarioAnulacion = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Facturas", x => x.Id);
                    table.CheckConstraint("CK_Facturas_Fechas", "[FechaVencimiento] >= [FechaEmision] AND DAY([Periodo]) = 1");
                    table.CheckConstraint("CK_Facturas_Importes", "[Subtotal] >= 0 AND [Itbis] >= 0 AND [Cdt] >= 0 AND [Isc] >= 0 AND [Total] >= 0 AND [SaldoPendiente] >= 0 AND [SaldoPendiente] <= [Total] AND [Total] = [Subtotal] + [Itbis] + [Cdt] + [Isc] + [AjusteRedondeo]");
                    table.ForeignKey(
                        name: "FK_Facturas_Contratos_ContratoId",
                        column: x => x.ContratoId,
                        principalTable: "Contratos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Facturas_ContratoId_Periodo",
                table: "Facturas",
                columns: new[] { "ContratoId", "Periodo" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Facturas");
        }
    }
}
