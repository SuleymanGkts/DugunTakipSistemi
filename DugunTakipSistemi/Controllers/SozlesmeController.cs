using DugunTakipSistemi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
namespace DugunTakipSistemi.Controllers;

public class SozlesmeController(ApplicationDbContext db) : Controller
{
    public IActionResult Index(int? rez, string? ara)
    {
        if (rez == null)
        {
            ViewBag.Ara = ara;
            ViewBag.Arsiv = db.Belgeler.AsNoTracking().OrderByDescending(b=>b.Id)
                .AsEnumerable().Where(b=>ara==null || Arama.Bul(b.No+" "+b.Ad,ara)).ToList();
            var liste = db.Rezervasyonlar.AsNoTracking().Include(x=>x.Musteri)
                .Where(x=>x.IptalZamani==null || x.SozlesmeDosyaYolu!=null)
                .OrderByDescending(x=>x.BaslangicTarihi).AsEnumerable()
                .Where(x=>ara==null || Arama.Bul(x.Musteri.AdSoyad+" "+x.Musteri.Telefon+" "+x.Musteri.GelinAdSoyad+" "+x.Musteri.DamatAdSoyad,ara)).ToList();
            return View(liste);
        }
        var r = db.Rezervasyonlar.Include(x => x.Musteri).Include(x => x.Paket).Include(x => x.Mekan).SingleOrDefault(x => x.Id == rez);
        if (r == null || r.IptalZamani!=null) return NotFound();
        var m = r.Musteri;
        var cift = string.Join(" & ", new[] {m.GelinAdSoyad,m.DamatAdSoyad}.Where(x=>!string.IsNullOrWhiteSpace(x)));
        var f = db.Firmalar.First();
        var paket = CekimPaketi.Oku(r);
        var hizmetler = paket == null ? "" : string.Concat(paket.Hizmetler()
            .Select(k=>$"\n• {k.Ad} — {k.Fiyat:N2} TL"));
        var b = new Belge
        {
            Ad = m.AdSoyad,
            RezId = r.Id,
            Firma = f.Unvan + "\n" + f.Iletisim,
            Logo = f.Logo,
            Metin = f.Metin,
            Bilgi = $"""
Müşteri     {m.AdSoyad} · {m.Telefon} · {m.Email}
Adres       {m.Adres ?? "—"}
{(cift.Length==0 ? "" : "Çift        "+cift)}

Çekim       {r.SozlesmeDetayi ?? "Belirtilmedi"} · {r.Mekan?.MekanAdi}
Zaman       {r.BaslangicTarihi:dd.MM.yyyy HH:mm} – {r.BitisTarihi:dd.MM.yyyy HH:mm}
Hizmet      {paket?.Ad ?? r.Paket?.PaketAdi ?? "Özel anlaşma"}{hizmetler}

Bedel       {r.ToplamUcret:N2} TL     Tahsil edilen   {r.AlinanKapora:N2} TL
Kalan       {r.KalanBakiye:N2} TL     Son ödeme   {r.Vade?.ToString("dd.MM.yyyy") ?? "Belirtilmedi"}
"""
        };
        ViewBag.Gelin=m.GelinAdSoyad;
        ViewBag.Damat=m.DamatAdSoyad;
        return View("Goster",b);
    }
    public IActionResult Goster(int id) => db.Belgeler.Find(id) is Belge b ? View(b) : NotFound();
    public IActionResult Eski(int id)
    {
        var url = db.Rezervasyonlar.Find(id)?.SozlesmeDosyaYolu;
        if (string.IsNullOrEmpty(url) || !url.StartsWith("/uploads/sozlesmeler/")) return NotFound();
        return LocalRedirect(url);
    }
}
