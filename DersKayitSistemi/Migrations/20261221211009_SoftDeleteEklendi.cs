using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DersKayitSistemi.Migrations
{
    /// <inheritdoc />
    public partial class SoftDeleteEklendi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "SilindiMi",
                table: "Dersler",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "SilindiMi",
                table: "DersKayitlari",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SilindiMi",
                table: "Dersler");

            migrationBuilder.DropColumn(
                name: "SilindiMi",
                table: "DersKayitlari");
        }
    }
}
