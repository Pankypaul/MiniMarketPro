using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MiniMarketPro.Migrations
{
    /// <inheritdoc />
    public partial class CompraGeneralConDescripcion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Note",
                table: "PurchaseItems",
                type: "TEXT",
                maxLength: 250,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Note",
                table: "PurchaseItems");
        }
    }
}
