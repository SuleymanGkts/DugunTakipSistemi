using System.Globalization;
using System.Text;

namespace DugunTakipSistemi.Models;

public static class Arama
{
    static string Sade(string s) => new string(s.Normalize(NormalizationForm.FormD)
        .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
        .ToArray()).Replace('ı','i').ToLowerInvariant();

    public static bool Bul(string metin, string? ara)
    {
        if (string.IsNullOrWhiteSpace(ara)) return true;
        var ad = Sade(metin);
        return Sade(ara).Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries).All(t => ad.Contains(t));
    }

    public static bool Eslesir(Musteri m, string? ara)
    {
        if (string.IsNullOrWhiteSpace(ara)) return true;
        if (ara.Any(char.IsDigit) && ara.All(c => char.IsDigit(c) || "+ ()-.".Contains(c)))
        {
            var tel = new string(ara.Where(char.IsDigit).ToArray());
            if(tel.StartsWith("0090") && tel.Length>4) tel=tel[4..];
            else if(tel.StartsWith("90") && tel.Length>2) tel=tel[2..];
            else if(tel.StartsWith('0') && tel.Length>1) tel=tel[1..];
            return new string((m.Telefon??"").Where(char.IsDigit).ToArray()).Contains(tel);
        }
        return Bul($"{m.AdSoyad} {m.GelinAdSoyad} {m.DamatAdSoyad} {m.Telefon}",ara);
    }
}
