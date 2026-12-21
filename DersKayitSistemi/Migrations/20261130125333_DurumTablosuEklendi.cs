using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DersKayitSistemi.Migrations
{
    /// <inheritdoc />
    public partial class DurumTablosuEklendi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DurumId",
                table: "DersKayitlari",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "Durumlar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DurumAdi = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    RenkSinifi = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Durumlar", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DersKayitlari_DurumId",
                table: "DersKayitlari",
                column: "DurumId");

            migrationBuilder.AddForeignKey(
                name: "FK_DersKayitlari_Durumlar_DurumId",
                table: "DersKayitlari",
                column: "DurumId",
                principalTable: "Durumlar",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DersKayitlari_Durumlar_DurumId",
                table: "DersKayitlari");

            migrationBuilder.DropTable(
                name: "Durumlar");

            migrationBuilder.DropIndex(
                name: "IX_DersKayitlari_DurumId",
                table: "DersKayitlari");

            migrationBuilder.DropColumn(
                name: "DurumId",
                table: "DersKayitlari");
        }
    }
}
