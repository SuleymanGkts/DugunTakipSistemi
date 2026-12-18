using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DugunTakipSistemi.Migrations
{
    /// <inheritdoc />
    public partial class IsletmePaneli : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "Silindi",
                table: "Teklifler",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "Silindi",
                table: "Tedarikciler",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "TeklifId",
                table: "Rezervasyonlar",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "Vade",
                table: "Rezervasyonlar",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Silindi",
                table: "Paketler",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Referans",
                table: "Odemeler",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Silindi",
                table: "Odemeler",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "Silindi",
                table: "Musteriler",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "Silindi",
                table: "GenelNotlar",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "AlacakId",
                table: "FinansHareketler",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DosyaId",
                table: "FinansHareketler",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Kategori",
                table: "FinansHareketler",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PersonelId",
                table: "FinansHareketler",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Silindi",
                table: "FinansHareketler",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "TedarikciId",
                table: "FinansHareketler",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Yontem",
                table: "FinansHareketler",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Belgeler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RezId = table.Column<int>(type: "int", nullable: false),
                    Surum = table.Column<int>(type: "int", nullable: false),
                    Tarih = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Ad = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Firma = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Logo = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Bilgi = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Metin = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Durum = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DosyaId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Belgeler", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Evraklar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Tip = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Veri = table.Column<byte[]>(type: "varbinary(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Evraklar", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Firmalar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Unvan = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Iletisim = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Logo = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Metin = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Baslangic = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Bitis = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Kapasite = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Firmalar", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Hesaplar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Ad = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Hash = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Rol = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Aktif = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Hesaplar", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Izler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Zaman = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Kullanici = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Islem = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Kayit = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Izler", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Rezervasyonlar_TeklifId",
                table: "Rezervasyonlar",
                column: "TeklifId",
                unique: true,
                filter: "[TeklifId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Belgeler_RezId_Surum",
                table: "Belgeler",
                columns: new[] { "RezId", "Surum" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Hesaplar_Ad",
                table: "Hesaplar",
                column: "Ad",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Belgeler");

            migrationBuilder.DropTable(
                name: "Evraklar");

            migrationBuilder.DropTable(
                name: "Firmalar");

            migrationBuilder.DropTable(
                name: "Hesaplar");

            migrationBuilder.DropTable(
                name: "Izler");

            migrationBuilder.DropIndex(
                name: "IX_Rezervasyonlar_TeklifId",
                table: "Rezervasyonlar");

            migrationBuilder.DropColumn(
                name: "Silindi",
                table: "Teklifler");

            migrationBuilder.DropColumn(
                name: "Silindi",
                table: "Tedarikciler");

            migrationBuilder.DropColumn(
                name: "TeklifId",
                table: "Rezervasyonlar");

            migrationBuilder.DropColumn(
                name: "Vade",
                table: "Rezervasyonlar");

            migrationBuilder.DropColumn(
                name: "Silindi",
                table: "Paketler");

            migrationBuilder.DropColumn(
                name: "Referans",
                table: "Odemeler");

            migrationBuilder.DropColumn(
                name: "Silindi",
                table: "Odemeler");

            migrationBuilder.DropColumn(
                name: "Silindi",
                table: "Musteriler");

            migrationBuilder.DropColumn(
                name: "Silindi",
                table: "GenelNotlar");

            migrationBuilder.DropColumn(
                name: "AlacakId",
                table: "FinansHareketler");

            migrationBuilder.DropColumn(
                name: "DosyaId",
                table: "FinansHareketler");

            migrationBuilder.DropColumn(
                name: "Kategori",
                table: "FinansHareketler");

            migrationBuilder.DropColumn(
                name: "PersonelId",
                table: "FinansHareketler");

            migrationBuilder.DropColumn(
                name: "Silindi",
                table: "FinansHareketler");

            migrationBuilder.DropColumn(
                name: "TedarikciId",
                table: "FinansHareketler");

            migrationBuilder.DropColumn(
                name: "Yontem",
                table: "FinansHareketler");
        }
    }
}
