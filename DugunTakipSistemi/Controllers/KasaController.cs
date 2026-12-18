using DugunTakipSistemi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
namespace DugunTakipSistemi.Controllers;

public record Satir(int Id, DateTime Tarih, string Tur, string Kategori, string Ad, string Aciklama, string Kanal, decimal Tutar, int? Dosya, bool Serbest, bool Odeme);
public class KasaController(ApplicationDbContext db) : Controller
{
    public static decimal Nakit(ApplicationDbContext db)
    {
        var acilis=db.Sayimlar.Where(x=>x.Acilis).Sum(x=>x.Tutar);
        return acilis+KasaDefteri.Topla(KasaDefteri.Liste(db).Where(x=>x.Kanal=="Nakit")).Net;
    }
    [HttpGet]
    public IActionResult Say()
    {
        ViewBag.Beklenen=Nakit(db);
        ViewBag.Acilis=db.Sayimlar.SingleOrDefault(x=>x.Acilis);
        return View(db.Sayimlar.Where(x=>!x.Acilis).OrderByDescending(x=>x.Zaman).Take(60).ToList());
    }
    [Authorize(Roles="Admin"),HttpPost]
    public IActionResult Say(bool acilis,decimal? tutar,string? not)
    {
        using var tx=db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable);
        if(!ModelState.IsValid || tutar==null || tutar<0 || tutar>9999999999999999m || decimal.Round(tutar.Value,2)!=tutar ||
            db.Sayimlar.Any(x=>x.Acilis)==acilis)
        {TempData["Bilgi"]="Açılış kaydını ve tutarı kontrol edin.";return RedirectToAction("Say");}
        var beklenen=acilis?0:Nakit(db);
        db.Add(new Sayim{Acilis=acilis,Tutar=tutar.Value,Beklenen=beklenen,Not=not,Kullanici=db.Kullanici});
        db.SaveChanges();tx.Commit();
        TempData["Bilgi"]=acilis?"Açılış kaydedildi.":$"Sayım kaydedildi. Fark {tutar-beklenen:N2} ₺.";
        return RedirectToAction("Say");
    }

    [HttpGet]
    public IActionResult Index(string tur = "Gider", DateTime? ilk = null, DateTime? son = null, string? ara = null, string? kategori = null, string? kanal = null, bool excel = false)
    {
        if (tur is not ("Gider" or "Gelir" or "Kasa")) return BadRequest();
        if(!ModelState.IsValid || son?.Year==9999 || ilk?.Date>son?.Date)
            return BadRequest("Başlangıç ve bitiş tarihlerini kontrol edin.");
        var rows=KasaDefteri.Liste(db,ilk?.Date,son?.Date.AddDays(1),tur);
        ViewBag.Filtreli=ilk!=null || son!=null || !string.IsNullOrWhiteSpace(ara) || kategori!=null || kanal!=null;
        if(kanal!=null) kanal=KasaDefteri.Kanal(kanal);
        ViewBag.Tur = tur;
        ViewBag.Kategoriler = rows.Select(x => x.Kategori).Distinct().Order().ToList();
        ViewBag.Kanallar = rows.Select(x => x.Kanal).Distinct().Order().ToList();
        rows = rows.Where(x => (string.IsNullOrWhiteSpace(ara) || Arama.Bul(x.Ad + " " + x.Aciklama,ara)) && (kategori == null || x.Kategori == kategori) && (kanal == null || x.Kanal == kanal)).ToList();
        ViewBag.Ozet=KasaDefteri.Topla(rows);
        if (excel) return File(Excel.Yaz(rows), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", tur + ".xlsx");
        return View(rows);
    }
    public IActionResult Kayit(int? id, string tur = "Gider")
    {
        if (!id.HasValue) return View(new FinansHareket { Tur = tur == "Gelir" ? "Ek Gelir" : "Gider", Tarih = DateTime.Today });
        var f = db.FinansHareketler.SingleOrDefault(x => x.Id == id);
        return f != null && KasaDefteri.Serbest(f) && f.Tur != "Manuel Alacak" ? View(f) : NotFound();
    }
    [HttpPost]
    public async Task<IActionResult> Kaydet([Bind("Id,Tur,Tarih,Tutar,Aciklama,Kategori,Yontem,MuhatapIsim")] FinansHareket g, IFormFile? fis)
    {
        if (g.Tur is not ("Gider" or "Ek Gelir") || g.Tutar <= 0 || decimal.Round(g.Tutar, 2) != g.Tutar || g.Tarih.Date > DateTime.Today || g.Tarih == default || string.IsNullOrWhiteSpace(g.Aciklama))
        {
            ModelState.AddModelError("", "Bugün veya önceki bir tarih, açıklama ve pozitif tutar girin."); return View("Kayit", g);
        }
        var f = g.Id == 0 ? new FinansHareket { Tur = g.Tur } : db.FinansHareketler.SingleOrDefault(x => x.Id == g.Id);
        if (f == null || !KasaDefteri.Serbest(f) || f.Tur != g.Tur) return BadRequest();
        using var tx = db.Database.BeginTransaction();
        if (fis != null)
        {
            var doc = await Dosyalar.Oku(fis);
            if (doc == null) { ModelState.AddModelError("", "En fazla 10 MB PDF, JPEG veya PNG yükleyin."); return View("Kayit", g); }
            db.Add(doc); db.SaveChanges(); f.DosyaId = doc.Id;
        }
        if (f.Id == 0) db.Add(f);
        if (f.Tarih.Date != g.Tarih.Date) f.Tarih = g.Tarih.Date == DateTime.Today ? DateTime.Now : g.Tarih.Date;
        f.Kategori = g.Kategori ?? "Diğer"; f.Yontem = KasaDefteri.Kanal(g.Yontem); f.Tutar = g.Tutar; f.MuhatapIsim = g.MuhatapIsim; f.Aciklama = g.Aciklama.Trim();
        db.SaveChanges(); tx.Commit(); TempData["Bilgi"] = "Kayıt kaydedildi.";
        return RedirectToAction("Index", new { tur = f.Tur == "Gider" ? "Gider" : "Gelir" });
    }
    public IActionResult Dosya(int id)
    {
        var d = db.Evraklar.Find(id);
        Response.Headers.CacheControl = "private, no-store";
        return d == null ? NotFound() : File(d.Veri, d.Tip, "Belge-" + id + Dosyalar.Uzanti(d.Tip));
    }
}
public static class Dosyalar
{
    public static string Uzanti(string tip) => tip switch { "image/png" => ".png", "image/jpeg" => ".jpg", _ => ".pdf" };
    public static async Task<Evrak?> Oku(IFormFile f, bool resim = false)
    {
        if (f.Length < 8 || f.Length > (resim ? 500000 : 10485760)) return null;
        using var ms = new MemoryStream(); await f.CopyToAsync(ms); var a = ms.ToArray();
        string? tip = a.Take(8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }) ? "image/png" : a[0] == 255 && a[1] == 216 && a[2] == 255 ? "image/jpeg" : !resim && System.Text.Encoding.ASCII.GetString(a, 0, 5) == "%PDF-" ? "application/pdf" : null;
        return tip == null ? null : new Evrak { Tip = tip, Veri = a };
    }
}
