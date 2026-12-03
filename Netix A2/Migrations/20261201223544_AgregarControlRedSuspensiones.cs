using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Netix.Migrations
{
    /// <inheritdoc />
    public partial class AgregarControlRedSuspensiones : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ConexionCorteId",
                table: "SuspensionesServicio",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaCorteConfirmadoUtc",
                table: "SuspensionesServicio",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaIntentoCorteUtc",
                table: "SuspensionesServicio",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaIntentoReactivacionUtc",
                table: "SuspensionesServicio",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FechaReactivacionConfirmadaUtc",
                table: "SuspensionesServicio",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RouterCorteId",
                table: "SuspensionesServicio",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UsuarioPppoeCorte",
                table: "SuspensionesServicio",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "UsuarioReactivacion",
                table: "SuspensionesServicio",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ConexionCorteId",
                table: "SuspensionesServicio");

            migrationBuilder.DropColumn(
                name: "FechaCorteConfirmadoUtc",
                table: "SuspensionesServicio");

            migrationBuilder.DropColumn(
                name: "FechaIntentoCorteUtc",
                table: "SuspensionesServicio");

            migrationBuilder.DropColumn(
                name: "FechaIntentoReactivacionUtc",
                table: "SuspensionesServicio");

            migrationBuilder.DropColumn(
                name: "FechaReactivacionConfirmadaUtc",
                table: "SuspensionesServicio");

            migrationBuilder.DropColumn(
                name: "RouterCorteId",
                table: "SuspensionesServicio");

            migrationBuilder.DropColumn(
                name: "UsuarioPppoeCorte",
                table: "SuspensionesServicio");

            migrationBuilder.DropColumn(
                name: "UsuarioReactivacion",
                table: "SuspensionesServicio");
        }
    }
}
