using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Despacho.Negocio.Datos.Migraciones
{
    /// <inheritdoc />
    public partial class DetallesDireccionEnvios : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DestinoApartamento",
                table: "Envios",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DestinoEdificio",
                table: "Envios",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DestinoIndicaciones",
                table: "Envios",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DestinoPiso",
                table: "Envios",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DestinoTipoLugar",
                table: "Envios",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Otro");

            migrationBuilder.AddColumn<string>(
                name: "OrigenApartamento",
                table: "Envios",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OrigenEdificio",
                table: "Envios",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OrigenIndicaciones",
                table: "Envios",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OrigenPiso",
                table: "Envios",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OrigenTipoLugar",
                table: "Envios",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Otro");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DestinoApartamento",
                table: "Envios");

            migrationBuilder.DropColumn(
                name: "DestinoEdificio",
                table: "Envios");

            migrationBuilder.DropColumn(
                name: "DestinoIndicaciones",
                table: "Envios");

            migrationBuilder.DropColumn(
                name: "DestinoPiso",
                table: "Envios");

            migrationBuilder.DropColumn(
                name: "DestinoTipoLugar",
                table: "Envios");

            migrationBuilder.DropColumn(
                name: "OrigenApartamento",
                table: "Envios");

            migrationBuilder.DropColumn(
                name: "OrigenEdificio",
                table: "Envios");

            migrationBuilder.DropColumn(
                name: "OrigenIndicaciones",
                table: "Envios");

            migrationBuilder.DropColumn(
                name: "OrigenPiso",
                table: "Envios");

            migrationBuilder.DropColumn(
                name: "OrigenTipoLugar",
                table: "Envios");
        }
    }
}
