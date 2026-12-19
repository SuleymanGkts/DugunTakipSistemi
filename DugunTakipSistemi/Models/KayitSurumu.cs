using System.Security.Cryptography;
using System.Text.Json;
namespace DugunTakipSistemi.Models;

public static class KayitSurumu
{
    public static string Kod(Rezervasyon r) => Convert.ToHexString(SHA256.HashData(
        JsonSerializer.SerializeToUtf8Bytes(new {
            r.Id,r.MusteriId,r.MekanId,r.PaketId,r.PaketSecimiJson,Baslangic=r.BaslangicTarihi.Ticks,Bitis=r.BitisTarihi.Ticks,
            r.Notlar,r.SozlesmeDetayi,r.Vade,r.ToplamUcret,r.AlinanKapora,r.Asama,r.IptalZamani,
            r.FotografVade,r.AlbumVade,r.FotografTeslim,r.AlbumTeslim
        })));
}
