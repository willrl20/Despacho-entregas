using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Despacho.Negocio.Datos.Migraciones
{
    /// <inheritdoc />
    public partial class MetodoPagoEnvios : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Los envíos que ya existen se crearon antes de poder elegir: quedan como pagados en efectivo.
            migrationBuilder.AddColumn<string>(
                name: "MetodoPago",
                table: "Envios",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Efectivo");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MetodoPago",
                table: "Envios");
        }
    }
}
