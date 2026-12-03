using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Netix.Migrations
{
    /// <inheritdoc />
    public partial class AgregarConfiguracionNotificaciones : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ConfiguracionesNotificacion",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Canal = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Proveedor = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    Usuario = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    Remitente = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: false),
                    Puerto = table.Column<int>(type: "int", nullable: true),
                    CredencialProtegida = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    FechaActualizacionUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Version = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConfiguracionesNotificacion", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ConfiguracionesNotificacion_Canal",
                table: "ConfiguracionesNotificacion",
                column: "Canal",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ConfiguracionesNotificacion");
        }
    }
}
