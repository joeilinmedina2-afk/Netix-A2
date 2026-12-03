using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Netix.Migrations
{
    public partial class AgregarPeriodoFacturacion : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PeriodoFacturacion",
                table: "FacturacionesClientes",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "MesActual");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PeriodoFacturacion",
                table: "FacturacionesClientes");
        }
    }
}