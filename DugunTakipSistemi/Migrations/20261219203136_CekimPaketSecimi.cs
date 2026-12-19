using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DugunTakipSistemi.Migrations
{
    /// <inheritdoc />
    public partial class CekimPaketSecimi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PaketSecimiJson",
                table: "Rezervasyonlar",
                type: "nvarchar(max)",
                nullable: true);

            // Eski özel anlaşmaları yeniden fiyatlandırma.
            migrationBuilder.Sql("""
                UPDATE r SET [PaketSecimiJson] = (
                    SELECT p.[PaketAdi] AS [Ad], JSON_QUERY(p.[IcerikJson]) AS [Kalemler]
                    FOR JSON PATH, WITHOUT_ARRAY_WRAPPER
                )
                FROM [Rezervasyonlar] r JOIN [Paketler] p ON p.[Id]=r.[PaketId]
                WHERE r.[ToplamUcret]=p.[Fiyat] AND ISJSON(p.[IcerikJson])=1
                  AND r.[IptalZamani] IS NULL AND r.[PaketSecimiJson] IS NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PaketSecimiJson",
                table: "Rezervasyonlar");
        }
    }
}
