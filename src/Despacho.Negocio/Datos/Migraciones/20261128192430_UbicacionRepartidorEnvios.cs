using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Despacho.Negocio.Datos.Migraciones
{
    /// <inheritdoc />
    public partial class UbicacionRepartidorEnvios : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "UbicacionActualizadaEnUtc",
                table: "Envios",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "UbicacionLatitud",
                table: "Envios",
                type: "float",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "UbicacionLongitud",
                table: "Envios",
                type: "float",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "UbicacionActualizadaEnUtc",
                table: "Envios");

            migrationBuilder.DropColumn(
                name: "UbicacionLatitud",
                table: "Envios");

            migrationBuilder.DropColumn(
                name: "UbicacionLongitud",
                table: "Envios");
        }
    }
}
