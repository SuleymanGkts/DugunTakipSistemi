using DugunTakipSistemi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
namespace DugunTakipSistemi.Controllers;

public class SozlesmeController(ApplicationDbContext db) : Controller
{
    public IActionResult Index(int? rez, string? ara, string? durum)
    {
        ViewBag.Rez = rez;
        var sec = db.Rezervasyonlar.Where(x=>x.IptalZamani==null).Include(x => x.Musteri).OrderByDescending(x => x.BaslangicTarihi).AsNoTracking().ToList();
        ViewBag.Sec = sec;
        return View(db.Belgeler.AsNoTracking().Where(b => (rez == null || b.RezId == rez) && (durum == null || b.Durum == durum))
            .OrderByDescending(b => b.Id).AsEnumerable().Where(x => ara == null || Arama.Bul(x.No + " " + x.Ad,ara)).ToList());
    }
    [HttpPost]
    public IActionResult Olustur(int rez, bool sifirla = false)
    {
        using var tx = db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable);
        var r = db.Rezervasyonlar.Include(x => x.Musteri).Include(x => x.Paket).Include(x => x.Mekan).SingleOrDefault(x => x.Id == rez);
        if (r == null || r.IptalZamani!=null) return NotFound();
        var once = db.Belgeler.Where(x => x.RezId == rez).OrderByDescending(x => x.Surum).FirstOrDefault();
        var m = r.Musteri;
        var cift = string.Join(" & ", new[] {m.GelinAdSoyad,m.DamatAdSoyad}.Where(x=>!string.IsNullOrWhiteSpace(x)));
        var f = db.Firmalar.First();
        var b = new Belge
        {
            Ad = m.AdSoyad,
            RezId = rez,
            Surum = (once?.Surum ?? 0) + 1,
            Firma = f.Unvan + "\n" + f.Iletisim,
            Logo = f.Logo,
            Metin = sifirla || once == null ? f.Metin : once.Metin,
            Bilgi = $"""
Müşteri     {m.AdSoyad} · {m.Telefon} · {m.Email}
Adres       {m.Adres ?? "—"}
{(cift.Length==0 ? "" : "Çift        "+cift)}

Çekim       {r.SozlesmeDetayi ?? "Belirtilmedi"} · {r.Mekan?.MekanAdi}
Zaman       {r.BaslangicTarihi:dd.MM.yyyy HH:mm} – {r.BitisTarihi:dd.MM.yyyy HH:mm}
Hizmet      {r.Paket?.PaketAdi ?? "Özel anlaşma"}
Notlar      {r.Notlar ?? "—"}

Bedel       {r.ToplamUcret:N2} TL     Tahsil edilen   {r.AlinanKapora:N2} TL
Kalan       {r.KalanBakiye:N2} TL     Son ödeme   {r.Vade?.ToString("dd.MM.yyyy") ?? "Belirtilmedi"}
"""
        };
        db.Add(b); db.SaveChanges(); tx.Commit(); return RedirectToAction("Goster", new { id = b.Id });
    }
    public IActionResult Goster(int id) => db.Belgeler.Find(id) is Belge b ? View(b) : NotFound();
    [HttpPost]
    public IActionResult Kaydet(int id, string metin, bool kilit)
    {
        var b = db.Belgeler.Find(id);
        if (b == null || db.Rezervasyonlar.Any(x=>x.Id==b.RezId && x.IptalZamani!=null) || b.Durum != "Taslak" || string.IsNullOrWhiteSpace(metin)) return BadRequest("Yalnızca dolu bir taslak kaydedilebilir.");
        b.Metin = metin;
        if (kilit) b.Durum = "İmza bekliyor";
        db.SaveChanges(); TempData["Bilgi"] = kilit ? "Sürüm kilitlendi. Yazdırabilir veya imzalı belgeyi ekleyebilirsiniz." : "Taslak kaydedildi.";
        return RedirectToAction("Goster", new { id });
    }
    [HttpPost]
    public async Task<IActionResult> Imza(int id, IFormFile? dosya)
    {
        var b = db.Belgeler.Find(id);
        if (b == null || db.Rezervasyonlar.Any(x=>x.Id==b.RezId && x.IptalZamani!=null) || b.Durum != "İmza bekliyor") return BadRequest();
        var doc = dosya == null ? null : await Dosyalar.Oku(dosya);
        if (doc == null) { TempData["Bilgi"] = "En fazla 10 MB PDF, PNG veya JPEG yükleyin."; return RedirectToAction("Goster", new { id }); }
        using var tx = db.Database.BeginTransaction();
        db.Add(doc); db.SaveChanges(); b.DosyaId = doc.Id; b.Durum = "İmzalandı"; db.SaveChanges(); tx.Commit();
        return RedirectToAction("Goster", new { id });
    }
    public IActionResult Eski(int id)
    {
        var url = db.Rezervasyonlar.Find(id)?.SozlesmeDosyaYolu;
        if (string.IsNullOrEmpty(url) || !url.StartsWith("/uploads/sozlesmeler/")) return NotFound();
        return LocalRedirect(url);
    }
}
