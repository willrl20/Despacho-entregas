using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Despacho.Negocio.Datos.Migraciones
{
    /// <inheritdoc />
    public partial class HistorialYPagosEnvios : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "HistorialEstadosEnvio",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EnvioId = table.Column<int>(type: "int", nullable: false),
                    EstadoAnterior = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    EstadoNuevo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    UsuarioId = table.Column<int>(type: "int", nullable: true),
                    FechaUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HistorialEstadosEnvio", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HistorialEstadosEnvio_Envios_EnvioId",
                        column: x => x.EnvioId,
                        principalTable: "Envios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PagosEnvio",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EnvioId = table.Column<int>(type: "int", nullable: false),
                    Metodo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Monto = table.Column<decimal>(type: "decimal(10,2)", precision: 10, scale: 2, nullable: false),
                    RepartidorId = table.Column<int>(type: "int", nullable: false),
                    CobradoEnUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PagosEnvio", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PagosEnvio_Envios_EnvioId",
                        column: x => x.EnvioId,
                        principalTable: "Envios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_HistorialEstadosEnvio_EnvioId",
                table: "HistorialEstadosEnvio",
                column: "EnvioId");

            migrationBuilder.CreateIndex(
                name: "IX_PagosEnvio_EnvioId",
                table: "PagosEnvio",
                column: "EnvioId",
                unique: true);

            // Mensajes de chat que apunten a un envío inexistente no podrían cumplir la relación nueva.
            migrationBuilder.Sql("DELETE FROM MensajesChat WHERE EnvioId NOT IN (SELECT Id FROM Envios);");

            migrationBuilder.AddForeignKey(
                name: "FK_MensajesChat_Envios_EnvioId",
                table: "MensajesChat",
                column: "EnvioId",
                principalTable: "Envios",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            // Envíos que ya existían: se registra su creación y, si ya se entregaron, su pago.
            migrationBuilder.Sql(@"
INSERT INTO HistorialEstadosEnvio (EnvioId, EstadoAnterior, EstadoNuevo, UsuarioId, FechaUtc)
SELECT Id, NULL, 'Pendiente', ClienteId, CreadoEnUtc FROM Envios;

INSERT INTO PagosEnvio (EnvioId, Metodo, Monto, RepartidorId, CobradoEnUtc)
SELECT Id, MetodoPago, Costo, RepartidorId, COALESCE(EntregadoEnUtc, CreadoEnUtc)
FROM Envios
WHERE Estado = 'Entregado' AND RepartidorId IS NOT NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_MensajesChat_Envios_EnvioId",
                table: "MensajesChat");

            migrationBuilder.DropTable(
                name: "HistorialEstadosEnvio");

            migrationBuilder.DropTable(
                name: "PagosEnvio");
        }
    }
}
