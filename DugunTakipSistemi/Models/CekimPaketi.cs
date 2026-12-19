using System.Text.Json;
using System.Security.Cryptography;

namespace DugunTakipSistemi.Models;

// Rezervasyonda katalog fiyatlarını sakla. Sonradan çıkarılan hizmetler yeniden seçilebilir.
public record CekimPaketi(string Ad, List<PaketKalemi> Kalemler, int[]? Secilen = null, string[]? EkKaynaklar = null)
{
    public static CekimPaketi Katalog(Paket p) => new(p.PaketAdi, p.Kalemler());
    public static CekimPaketi? Oku(Rezervasyon r) => r.PaketSecimiJson == null
        ? null : JsonSerializer.Deserialize<CekimPaketi>(r.PaketSecimiJson);

    private static string Anahtar(string ad) =>
        string.Join(" ", ad.Normalize().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
            .ToUpper(System.Globalization.CultureInfo.GetCultureInfo("tr-TR"));

    public int AnaAdet => Kalemler.Count - (EkKaynaklar?.Length ?? 0);

    public CekimPaketi EkleriGetir(int paketId, IEnumerable<Paket> katalog)
    {
        // Kaydedilen ek hizmetler, kaynak paket değişse bile anlaşma fiyatını korur.
        var mevcut = Kalemler.Select(k=>Anahtar(k.Ad)).ToHashSet();
        var liste = Kalemler.ToList();
        var kaynaklar = EkKaynaklar?.ToList() ?? new List<string>();
        var ekler = katalog.Where(p=>p.Id!=paketId && !string.IsNullOrEmpty(p.IcerikJson))
            .SelectMany(p=>p.Kalemler().Select(k=>(p.Id,p.PaketAdi,Kalem:k)))
            .Where(x=>Anahtar(x.Kalem.Ad)!=Anahtar("Paket bedeli"))
            .OrderBy(x=>x.Kalem.Fiyat).ThenBy(x=>x.Id);
        foreach (var e in ekler)
        {
            if (!mevcut.Add(Anahtar(e.Kalem.Ad))) continue;
            liste.Add(e.Kalem);
            kaynaklar.Add(e.PaketAdi);
        }
        return this with {Kalemler=liste, EkKaynaklar=kaynaklar.ToArray(),
            Secilen=Secilen ?? Enumerable.Range(0,AnaAdet).ToArray()};
    }

    public string Kod() => Convert.ToHexString(SHA256.HashData(
        JsonSerializer.SerializeToUtf8Bytes(new {Ad,Kalemler,EkKaynaklar})));
    public object Ekran() => new { ad=Ad, kalemler=Kalemler, secilen=Secilen, kaynaklar=EkKaynaklar, anaAdet=AnaAdet, kod=Kod() };
    public IEnumerable<PaketKalemi> Hizmetler() =>
        Kalemler.Where((_,i)=>Secilen == null || Secilen.Contains(i));

    public string? Sec(int[]? secim, decimal toplam)
    {
        if (secim == null || secim.Length == 0 || secim.Length > Kalemler.Count ||
            secim.Distinct().Count()!=secim.Length || secim.Any(i=>i<0 || i>=Kalemler.Count) ||
            secim.Sum(i=>Kalemler[i].Fiyat)!=toplam) return null;
        var ana = AnaAdet;
        var ek = secim.Where(i=>i>=ana).Order().ToArray();
        var kayit = this with {
            Kalemler=Kalemler.Take(ana).Concat(ek.Select(i=>Kalemler[i])).ToList(),
            Secilen=secim.Where(i=>i<ana).Concat(Enumerable.Range(ana,ek.Length)).ToArray(),
            EkKaynaklar=ek.Select(i=>EkKaynaklar![i-ana]).ToArray()
        };
        return JsonSerializer.Serialize(kayit);
    }
}
