using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Sistema_Facturacion.Migrations
{
    /// <inheritdoc />
    public partial class AddFacturaCodigo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Codigo",
                table: "Facturas",
                type: "varchar(32)",
                maxLength: 32,
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_Facturas_Codigo",
                table: "Facturas",
                column: "Codigo",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Facturas_Codigo",
                table: "Facturas");

            migrationBuilder.DropColumn(
                name: "Codigo",
                table: "Facturas");
        }
    }
}
