using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Despacho.Negocio.Datos.Migraciones
{
    /// <inheritdoc />
    public partial class CodigosConfirmacionEnvios : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CodigoEntrega",
                table: "Envios",
                type: "nvarchar(4)",
                maxLength: 4,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CodigoRecogida",
                table: "Envios",
                type: "nvarchar(4)",
                maxLength: 4,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IntentosEntrega",
                table: "Envios",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "IntentosRecogida",
                table: "Envios",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.Sql(@"
UPDATE Envios
SET CodigoRecogida = RIGHT('0000' + CAST(CAST(CRYPT_GEN_RANDOM(4) AS bigint) % 10000 AS varchar(4)), 4)
WHERE Estado NOT IN ('Entregado', 'Cancelado')");

            migrationBuilder.Sql(@"
UPDATE Envios
SET CodigoEntrega = RIGHT('0000' + CAST((CAST(CodigoRecogida AS bigint) + 1 + CAST(CRYPT_GEN_RANDOM(4) AS bigint) % 9999) % 10000 AS varchar(4)), 4)
WHERE Estado NOT IN ('Entregado', 'Cancelado')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CodigoEntrega",
                table: "Envios");

            migrationBuilder.DropColumn(
                name: "CodigoRecogida",
                table: "Envios");

            migrationBuilder.DropColumn(
                name: "IntentosEntrega",
                table: "Envios");

            migrationBuilder.DropColumn(
                name: "IntentosRecogida",
                table: "Envios");
        }
    }
}
