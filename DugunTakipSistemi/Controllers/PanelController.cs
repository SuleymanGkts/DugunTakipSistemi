using DugunTakipSistemi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
namespace DugunTakipSistemi.Controllers;

public class PanelController(ApplicationDbContext db) : Controller
{
    public IActionResult Rapor() => View();
    public IActionResult Ekstre(int? id)
    {
        ViewBag.Liste = db.Musteriler.AsNoTracking().OrderBy(x => x.AdSoyad).ToList();
        ViewBag.Diger = db.FinansHareketler.AsNoTracking().Where(x => id != null && x.MusteriId == id && (x.Tur == "Manuel Alacak" || x.AlacakId != null || x.IadeRezId!=null)).OrderByDescending(x => x.Tarih).ToList();
        return View(db.Musteriler.Include(m => m.Rezervasyonlar).ThenInclude(r => r.Odemeler).AsNoTracking().FirstOrDefault(x => x.Id == id));
    }
    public IActionResult Personel()
    {
        ViewBag.Odenen = db.FinansHareketler.Where(x => x.PersonelId != null).OrderByDescending(x => x.Tarih).ToList();
        ViewBag.Rez = db.Rezervasyonlar.Where(x=>x.IptalZamani==null).Include(x => x.Musteri).OrderByDescending(x => x.BaslangicTarihi).ToList();
        return View(db.Personeller.Include(x => x.Rezervasyonlar).OrderBy(x => x.AdSoyad).ToList());
    }
    [HttpPost]
    public IActionResult Ekle(string ad, string gorev, decimal ucret, string? tel)
    {
        if (string.IsNullOrWhiteSpace(ad) || string.IsNullOrWhiteSpace(gorev) || ucret < 0 || decimal.Round(ucret,2)!=ucret || !ModelState.IsValid) return BadRequest();
        db.Add(new Personel { AdSoyad = ad.Trim(), Gorevi = gorev, GunlukUcret = ucret, Telefon = tel }); db.SaveChanges();
        return RedirectToAction("Personel");
    }
    [HttpPost]
    public IActionResult Gorev(int id, int rez, bool cikar)
    {
        using var tx = db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable);
        var p = db.Personeller.Include(x => x.Rezervasyonlar).SingleOrDefault(x => x.Id == id); var r = db.Rezervasyonlar.SingleOrDefault(x => x.Id == rez);
        if(p==null || r==null){TempData["Bilgi"]="Personel veya çekim bulunamadı. Listeyi yenileyin.";return RedirectToAction("Personel");}
        if(r.IptalZamani!=null)return BadRequest();
        if (!cikar && !p.Rezervasyonlar.Contains(r))
        {
            if(p.Rezervasyonlar.Any(x=>x.IptalZamani==null && x.BaslangicTarihi<r.BitisTarihi && x.BitisTarihi>r.BaslangicTarihi))
            {
                TempData["Bilgi"]="Personelin bu saatte çekimi var.";
                return RedirectToAction("Personel");
            }
            p.Rezervasyonlar.Add(r);
        }
        if (cikar)
        {
            p.Rezervasyonlar.Remove(r);
            if (Hak(p) < db.FinansHareketler.Where(x => x.PersonelId == id).Sum(x => x.Tutar))
            {
                TempData["Bilgi"] = "Ödenmiş hak edişi önce kasadan geri alın."; return RedirectToAction("Personel");
            }
        }
        db.SaveChanges(); tx.Commit(); return RedirectToAction("Personel");
    }
    public static decimal Hak(Personel p) => p.Rezervasyonlar.Where(x => x.BitisTarihi <= DateTime.Now).Select(x => x.BaslangicTarihi.Date).Distinct().Count() * p.GunlukUcret;
    [HttpPost]
    public IActionResult Ode(int id, decimal tutar, string yontem)
    {
        using var tx = db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable);
        var p = db.Personeller.Include(x => x.Rezervasyonlar).SingleOrDefault(x => x.Id == id);
        if(p==null){TempData["Bilgi"]="Personel bulunamadı. Listeyi yenileyin.";return RedirectToAction("Personel");}
        if(!ModelState.IsValid || decimal.Round(tutar,2)!=tutar || yontem is not ("Nakit" or "Banka"))
        {TempData["Bilgi"]="Tutarı ve ödeme kanalını kontrol edin.";return RedirectToAction("Personel");}
        if (tutar <= 0 || tutar > Hak(p) - db.FinansHareketler.Where(x => x.PersonelId == id).Sum(x => x.Tutar))
        {
            TempData["Bilgi"] = "Tutar ödenebilir bakiyeyi aşamaz."; return RedirectToAction("Personel");
        }
        db.Add(new FinansHareket { PersonelId = id, Tur = "Gider", Kategori = "Personel", Yontem = yontem, Tutar = tutar, Tarih = DateTime.Now, MuhatapIsim = p.AdSoyad, Aciklama = "Hak ediş ödemesi" });
        db.SaveChanges(); tx.Commit(); return RedirectToAction("Personel");
    }
}
