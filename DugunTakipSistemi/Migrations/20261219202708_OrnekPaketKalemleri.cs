using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DugunTakipSistemi.Migrations
{
    /// <inheritdoc />
    public partial class OrnekPaketKalemleri : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE p
                SET [IcerikJson] = v.[Icerik]
                FROM [Paketler] AS p
                INNER JOIN (VALUES
                    (N'Dış çekim ve albüm', 24000,
                     N'[{"Ad":"Dış mekân fotoğraf çekimi","Fiyat":12000},{"Ad":"30 × 40 cm panoramik albüm","Fiyat":7000},{"Ad":"Drone ile havadan çekim","Fiyat":5000}]'),
                    (N'Portre serisi', 12000,
                     N'[{"Ad":"Stüdyoda portre çekimi","Fiyat":7000},{"Ad":"10 fotoğrafa rötuş","Fiyat":3000},{"Ad":"20 × 20 cm mini albüm","Fiyat":2000}]'),
                    (N'Stüdyo ikili', 9000,
                     N'[{"Ad":"Stüdyoda çift fotoğraf çekimi","Fiyat":6000},{"Ad":"5 fotoğrafa rötuş","Fiyat":2000},{"Ad":"2 adet 20 × 30 cm fotoğraf baskısı","Fiyat":1000}]')
                ) AS v([Ad], [Tutar], [Icerik])
                    ON p.[PaketAdi] COLLATE Latin1_General_100_BIN2 = v.[Ad]
                   AND p.[Fiyat] = v.[Tutar]
                WHERE p.[Silindi] = 0 AND p.[IcerikJson] IS NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Kullanıcının kaydettiği aynı içerikleri geri alma sırasında silme.
        }
    }
}
