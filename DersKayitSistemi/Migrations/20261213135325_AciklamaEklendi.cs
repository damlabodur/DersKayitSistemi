using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DersKayitSistemi.Migrations
{
  
    public partial class AciklamaEklendi : Migration
    {
       
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Aciklama",
                table: "DersKayitlari",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "KayitBelgeleri",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DersKayitId = table.Column<int>(type: "int", nullable: false),
                    OrijinalDosyaAdi = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    KaydedilenDosyaAdi = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DosyaYolu = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    YuklenmeTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    YukleyenKullanici = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KayitBelgeleri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_KayitBelgeleri_DersKayitlari_DersKayitId",
                        column: x => x.DersKayitId,
                        principalTable: "DersKayitlari",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_KayitBelgeleri_DersKayitId",
                table: "KayitBelgeleri",
                column: "DersKayitId");
        }

        
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "KayitBelgeleri");

            migrationBuilder.DropColumn(
                name: "Aciklama",
                table: "DersKayitlari");
        }
    }
}
