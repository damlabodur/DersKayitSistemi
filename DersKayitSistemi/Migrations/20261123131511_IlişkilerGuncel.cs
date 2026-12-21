using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DersKayitSistemi.Migrations
{
    /// <inheritdoc />
    public partial class IlişkilerGuncel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DersKodu",
                table: "Dersler",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "DersTurId",
                table: "Dersler",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DonemId",
                table: "Dersler",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "DersTurleri",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TurAdi = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DersTurleri", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Donemler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DonemAdi = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Donemler", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Dersler_DersTurId",
                table: "Dersler",
                column: "DersTurId");

            migrationBuilder.CreateIndex(
                name: "IX_Dersler_DonemId",
                table: "Dersler",
                column: "DonemId");

            migrationBuilder.AddForeignKey(
                name: "FK_Dersler_DersTurleri_DersTurId",
                table: "Dersler",
                column: "DersTurId",
                principalTable: "DersTurleri",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Dersler_Donemler_DonemId",
                table: "Dersler",
                column: "DonemId",
                principalTable: "Donemler",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Dersler_DersTurleri_DersTurId",
                table: "Dersler");

            migrationBuilder.DropForeignKey(
                name: "FK_Dersler_Donemler_DonemId",
                table: "Dersler");

            migrationBuilder.DropTable(
                name: "DersTurleri");

            migrationBuilder.DropTable(
                name: "Donemler");

            migrationBuilder.DropIndex(
                name: "IX_Dersler_DersTurId",
                table: "Dersler");

            migrationBuilder.DropIndex(
                name: "IX_Dersler_DonemId",
                table: "Dersler");

            migrationBuilder.DropColumn(
                name: "DersKodu",
                table: "Dersler");

            migrationBuilder.DropColumn(
                name: "DersTurId",
                table: "Dersler");

            migrationBuilder.DropColumn(
                name: "DonemId",
                table: "Dersler");
        }
    }
}
