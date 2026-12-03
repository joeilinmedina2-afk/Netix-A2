using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Netix.Migrations
{
    /// <inheritdoc />
    public partial class AgregarConceptosFactura : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ConceptosFactura",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ContratoId = table.Column<int>(type: "int", nullable: false),
                    FacturaId = table.Column<int>(type: "int", nullable: true),
                    Tipo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    Importe = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    OperacionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Cancelado = table.Column<bool>(type: "bit", nullable: false),
                    FechaUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Usuario = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    FechaCancelacionUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    UsuarioCancelacion = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    MotivoCancelacion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConceptosFactura", x => x.Id);
                    table.CheckConstraint("CK_Conceptos_Importe", "([Tipo] = 'Descuento' AND [Importe] < 0) OR ([Tipo] IN ('Mensualidad','Instalacion','Reconexion','Servicio') AND [Importe] > 0)");
                    table.ForeignKey(
                        name: "FK_ConceptosFactura_Contratos_ContratoId",
                        column: x => x.ContratoId,
                        principalTable: "Contratos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ConceptosFactura_Facturas_FacturaId",
                        column: x => x.FacturaId,
                        principalTable: "Facturas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ConceptosFactura_ContratoId_FacturaId",
                table: "ConceptosFactura",
                columns: new[] { "ContratoId", "FacturaId" });

            migrationBuilder.CreateIndex(
                name: "IX_ConceptosFactura_FacturaId",
                table: "ConceptosFactura",
                column: "FacturaId");

            migrationBuilder.CreateIndex(
                name: "IX_ConceptosFactura_OperacionId",
                table: "ConceptosFactura",
                column: "OperacionId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ConceptosFactura");
        }
    }
}
