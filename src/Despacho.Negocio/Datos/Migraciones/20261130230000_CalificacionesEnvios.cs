using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Despacho.Negocio.Datos.Migraciones
{
    /// <inheritdoc />
    public partial class CalificacionesEnvios : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Calificacion",
                table: "Envios",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CalificadoEnUtc",
                table: "Envios",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ComentarioCalificacion",
                table: "Envios",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Calificacion",
                table: "Envios");

            migrationBuilder.DropColumn(
                name: "CalificadoEnUtc",
                table: "Envios");

            migrationBuilder.DropColumn(
                name: "ComentarioCalificacion",
                table: "Envios");
        }
    }
}
