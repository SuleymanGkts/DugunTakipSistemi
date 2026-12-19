using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DugunTakipSistemi.Models;

internal static class Gecis
{
    // Yalnızca bu uygulamanın bilinen, sıralı yükseltme zincirini çalıştır.
    internal static bool Sirali(string[] zincir, string[] eski) =>
        eski.Length > 0 && eski.Length <= zincir.Length &&
        eski.SequenceEqual(zincir.Take(eski.Length)) &&
        zincir.LastOrDefault() == "20261219202708_OrnekPaketKalemleri";

    internal static async Task<Dictionary<string,long>> Say(ApplicationDbContext db)
    {
        // Eski tabloları yeni EF modelindeki henüz bulunmayan sütunlarla sorgulama.
        var sayilar = new Dictionary<string,long>(StringComparer.Ordinal);
        await db.Database.OpenConnectionAsync();
        try
        {
            await using var cmd = db.Database.GetDbConnection().CreateCommand();
            cmd.CommandText = "SELECT QUOTENAME(SCHEMA_NAME(schema_id))+'.'+QUOTENAME(name) FROM sys.tables WHERE is_ms_shipped=0 AND name <> '__EFMigrationsHistory'";
            var tablolar = new List<string>();
            await using (var rows = await cmd.ExecuteReaderAsync())
                while (await rows.ReadAsync()) tablolar.Add(rows.GetString(0));
            if (!tablolar.Contains("[dbo].[Musteriler]") || !tablolar.Contains("[dbo].[Rezervasyonlar]"))
                throw new InvalidOperationException("Temel tablolar bulunamadı. Geçiş durduruldu.");
            foreach (var tablo in tablolar)
            {
                cmd.CommandText = "SELECT COUNT_BIG(*) FROM "+tablo;
                sayilar[tablo] = (long)(await cmd.ExecuteScalarAsync())!;
            }
            return sayilar;
        }
        finally { await db.Database.CloseConnectionAsync(); }
    }

    internal static void Kontrol(Dictionary<string,long> once, Dictionary<string,long> sonra)
    {
        foreach (var (tablo, adet) in once)
            if (!sonra.TryGetValue(tablo, out var kalan) || kalan != adet)
                throw new InvalidOperationException($"Kayıt sayısı değişti ({tablo}). Doğrulanan geçiş yedeğini kontrol edin.");
    }

    internal static string? EskiAd(string klasor)
    {
        var dosya = Path.Combine(klasor,"admin_auth.json");
        if (!File.Exists(dosya)) return null;
        try
        {
            using var akim = File.OpenRead(dosya);
            using var json = JsonDocument.Parse(akim);
            if (json.RootElement.ValueKind == JsonValueKind.Object &&
                json.RootElement.TryGetProperty("KullaniciAdi",out var alan) && alan.ValueKind == JsonValueKind.String)
            {
                var ad = alan.GetString()?.Trim();
                if (ad is {Length: >0 and <= 128} && !ad.Any(char.IsControl)) return ad;
            }
        }
        catch(JsonException) { Console.WriteLine("Eski hesap dosyası okunamadı. Kullanıcı adını girin."); }
        return null;
    }

    internal static Hesap Yonetici(string klasor)
    {
        var ad = EskiAd(klasor);
        Console.WriteLine("İlk açılış • Eski parolayı tekrar kullanmayın. Bu işlem bir kez yapılır.");
        if (ad != null) Console.WriteLine($"Eski yönetici adı bulundu: {ad}");
        while (string.IsNullOrWhiteSpace(ad) || ad.Length>128 || ad.Any(char.IsControl))
        {
            Console.Write("Yönetici kullanıcı adı: ");
            ad = Console.ReadLine()?.Trim() ?? throw new EndOfStreamException();
        }
        while (true)
        {
            Console.Write("Yeni parola (en az 12 karakter, yazarken görünmez): ");
            var pw = Parola();
            Console.Write("Yeni parola tekrar: ");
            var tekrar = Parola();
            if (pw != tekrar || pw.Trim().Length < 12)
            {
                Console.WriteLine("Parolalar aynı ve en az 12 karakter olmalı.");
                continue;
            }
            var h = new Hesap { Ad=ad, Rol="Admin", Aktif=true };
            h.Hash = new PasswordHasher<Hesap>().HashPassword(h,pw);
            return h;
        }
    }

    static string Parola()
    {
        var value=new System.Text.StringBuilder();
        while(true)
        {
            var k=Console.ReadKey(true);
            if(k.Key==ConsoleKey.Enter){Console.WriteLine();return value.ToString();}
            if(k.Key==ConsoleKey.Backspace){if(value.Length>0)value.Length--;}
            else if(!char.IsControl(k.KeyChar))value.Append(k.KeyChar);
        }
    }
}
