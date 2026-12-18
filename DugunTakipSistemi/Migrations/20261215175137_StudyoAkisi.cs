using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DugunTakipSistemi.Migrations
{
    /// <inheritdoc />
    public partial class StudyoAkisi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "AlbumTeslim",
                table: "Rezervasyonlar",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "AlbumVade",
                table: "Rezervasyonlar",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Asama",
                table: "Rezervasyonlar",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FotografTeslim",
                table: "Rezervasyonlar",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FotografVade",
                table: "Rezervasyonlar",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "IptalNedeni",
                table: "Rezervasyonlar",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "IptalZamani",
                table: "Rezervasyonlar",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IadeRezId",
                table: "FinansHareketler",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Mesajlar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Anahtar = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MusteriId = table.Column<int>(type: "int", nullable: false),
                    Zaman = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Durum = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Gorev = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Mesajlar", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Sayimlar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Zaman = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Acilis = table.Column<bool>(type: "bit", nullable: false),
                    Beklenen = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Tutar = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Not = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Kullanici = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Sayimlar", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FinansHareketler_IadeRezId",
                table: "FinansHareketler",
                column: "IadeRezId");

            migrationBuilder.CreateIndex(
                name: "IX_Mesajlar_Anahtar",
                table: "Mesajlar",
                column: "Anahtar",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Sayimlar_Acilis",
                table: "Sayimlar",
                column: "Acilis",
                unique: true,
                filter: "[Acilis] = 1");

            migrationBuilder.AddForeignKey(
                name: "FK_FinansHareketler_Rezervasyonlar_IadeRezId",
                table: "FinansHareketler",
                column: "IadeRezId",
                principalTable: "Rezervasyonlar",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_FinansHareketler_Rezervasyonlar_IadeRezId",
                table: "FinansHareketler");

            migrationBuilder.DropTable(
                name: "Mesajlar");

            migrationBuilder.DropTable(
                name: "Sayimlar");

            migrationBuilder.DropIndex(
                name: "IX_FinansHareketler_IadeRezId",
                table: "FinansHareketler");

            migrationBuilder.DropColumn(
                name: "AlbumTeslim",
                table: "Rezervasyonlar");

            migrationBuilder.DropColumn(
                name: "AlbumVade",
                table: "Rezervasyonlar");

            migrationBuilder.DropColumn(
                name: "Asama",
                table: "Rezervasyonlar");

            migrationBuilder.DropColumn(
                name: "FotografTeslim",
                table: "Rezervasyonlar");

            migrationBuilder.DropColumn(
                name: "FotografVade",
                table: "Rezervasyonlar");

            migrationBuilder.DropColumn(
                name: "IptalNedeni",
                table: "Rezervasyonlar");

            migrationBuilder.DropColumn(
                name: "IptalZamani",
                table: "Rezervasyonlar");

            migrationBuilder.DropColumn(
                name: "IadeRezId",
                table: "FinansHareketler");
        }
    }
}
