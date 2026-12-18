using DugunTakipSistemi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
namespace DugunTakipSistemi.Controllers;

using Microsoft.AspNetCore.Identity;
public record Silinen(string Tip, int Id, string Ozet);
[Authorize(Roles = "Admin")]
public class YonetimController(ApplicationDbContext db, Yedek yedek) : Controller
{
    [HttpPost]
    public IActionResult Etkinlestir(string? kod) =>
        Bildir(Lisans.Kur(kod)?"Lisans etkinleştirildi.":"Lisans geçersiz. Cihaz kodunu ve tarihi kontrol edin.");
    public IActionResult Index()
    {
        ViewBag.Hesaplar = db.Hesaplar.AsNoTracking().OrderBy(x => x.Ad).ToList();
        ViewBag.Yedekler = yedek.Liste();
        return View(db.Firmalar.First());
    }
    [HttpPost]
    public async Task<IActionResult> FirmaKaydet(Firma model, IFormFile? logo, bool ornek = false)
    {
        if (string.IsNullOrWhiteSpace(model.Unvan) || (!ornek && string.IsNullOrWhiteSpace(model.Metin))) return Bildir("Firma, şablon ve tarihleri kontrol edin.");
        var f = db.Firmalar.First();
        if (logo != null)
        {
            var a = await Dosyalar.Oku(logo, true);
            if (a == null) return Bildir("Logo PNG veya JPEG olmalı ve 500 KB sınırını aşmamalı.");
            f.Logo = "data:" + a.Tip + ";base64," + Convert.ToBase64String(a.Veri);
        }
        f.Unvan = model.Unvan.Trim(); f.Iletisim = model.Iletisim; f.Metin = ornek ? Firma.Ornek : model.Metin;
        db.SaveChanges();
        return Bildir("Firma ayarları kaydedildi. Mevcut sözleşmeler değişmedi.");
    }
    IActionResult Bildir(string s) { TempData["Bilgi"] = s; return RedirectToAction("Index"); }
    [HttpPost]
    public IActionResult Kullanici(string ad, string parola, string rol)
    {
        if(User.HasClaim(c=>c.Type==DenemeOturumu.Etiket)) return Bildir("Bu işlem için kendi yönetici hesabınızla giriş yapın.");
        if (string.IsNullOrWhiteSpace(ad) || string.IsNullOrWhiteSpace(parola) || parola.Trim().Length < 12 || rol is not ("Admin" or "Personel" or "Okuyucu") || db.Hesaplar.Any(x => x.Ad == ad.Trim())) return Bildir("Farklı bir kullanıcı adı ve en az 12 karakterli parola girin.");
        var h = new Hesap { Ad = ad.Trim(), Rol = rol };
        h.Hash = new PasswordHasher<Hesap>().HashPassword(h, parola.Trim()); db.Add(h); db.SaveChanges(); return Bildir("Kullanıcı oluşturuldu.");
    }
    [HttpPost]
    public IActionResult Durum(int id)
    {
        if(User.HasClaim(c=>c.Type==DenemeOturumu.Etiket)) return Bildir("Bu işlem için kendi yönetici hesabınızla giriş yapın.");
        var h = db.Hesaplar.SingleOrDefault(x => x.Id == id); if(h==null)return Bildir("Kullanıcı bulunamadı. Listeyi yenileyin.");
        if (h.Ad == User.Identity!.Name) return Bildir("Kendi hesabınızı kapatamazsınız.");
        h.Aktif = !h.Aktif; db.SaveChanges(); return Bildir("Hesap durumu güncellendi.");
    }
    [HttpPost]
    public async Task<IActionResult> HariciDisk(string? disk,bool kapat)
    {
        if(!kapat && string.IsNullOrEmpty(disk))return Bildir("Bir disk seçin.");
        try{await yedek.Disk(kapat?null:disk);return Bildir(Harici.Bilgi);}
        catch(Exception e)when(e is IOException or UnauthorizedAccessException){return Bildir("Disk yazılamıyor. Bağlantıyı kontrol edin.");}
    }
    [HttpPost]
    public async Task<IActionResult> Yedekle()
    {
        await yedek.Al(); db.Add(new Iz { Kullanici = db.Kullanici, Islem = "Yedek", Kayit = "Veritabanı" }); db.SaveChanges();
        return Bildir("Yedek alındı ve doğrulandı.");
    }
    [HttpPost]
    public async Task<IActionResult> Yukle(string ad, string onay, string parola)
    {
        if(User.HasClaim(c=>c.Type==DenemeOturumu.Etiket)) return Bildir("Bu işlem için kendi yönetici hesabınızla giriş yapın.");
        if(!string.IsNullOrWhiteSpace(HttpContext.RequestServices.GetRequiredService<IConfiguration>()["Studyo:Domain"]))
            return Bildir("Geri yükleme için sunucuda bakım modu gerekir.");
        var h = db.Hesaplar.Single(x => x.Ad == User.Identity!.Name);
        if (onay != "GERİ YÜKLE" || string.IsNullOrEmpty(parola) || new PasswordHasher<Hesap>().VerifyHashedPassword(h, h.Hash, parola) == PasswordVerificationResult.Failed) return Bildir("Onay veya parola hatalı.");
        var mig = "20261215175137_StudyoAkisi";
        if (!yedek.Liste().Any(x => x.Name == ad && System.IO.File.Exists(x.FullName + "." + mig))) return Bildir("Bu sürümden önceki yedekler için ayrı bir aktarım gerekir.");
        await yedek.Geri(ad); db.ChangeTracker.Clear();
        db.Add(new Iz { Kullanici = db.Kullanici, Islem = "Geri yükleme", Kayit = ad }); db.SaveChanges();
        return Bildir("Yedek geri yüklendi. Yeniden giriş gerekebilir.");
    }
    public IActionResult Gecmis()
    {
        var liste = new List<Silinen>();
        void Ekle<T>(Func<T, string> ad) where T : class
        {
            foreach (var x in db.Set<T>().IgnoreQueryFilters().Where(x => EF.Property<bool>(x, "Silindi")).ToList())
                liste.Add(new(typeof(T).Name, (int)db.Entry(x).Property("Id").CurrentValue!, ad(x)));
        }
        Ekle<Musteri>(x => x.AdSoyad); Ekle<GenelNot>(x => x.Icerik); Ekle<Teklif>(x => x.MusteriAdSoyad);
        Ekle<Paket>(x => x.PaketAdi); Ekle<Tedarikci>(x => x.Ad);
        Ekle<FinansHareket>(x => $"{x.Aciklama} · {x.Tutar:N2} ₺"); Ekle<Odeme>(x => $"Rezervasyon #{x.RezervasyonId} · {x.Tutar:N2} ₺");
        ViewBag.Silinen = liste;
        return View(db.Izler.OrderByDescending(x => x.Id).Take(300).ToList());
    }
    [HttpPost]
    public IActionResult GeriAl(string tip, int id)
    {
        using var tx = db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable);
        T? Bul<T>() where T : class => db.Set<T>().IgnoreQueryFilters().SingleOrDefault(x => EF.Property<int>(x, "Id") == id && EF.Property<bool>(x, "Silindi"));
        object? x = tip switch { "Musteri" => Bul<Musteri>(), "Paket" => Bul<Paket>(), "GenelNot" => Bul<GenelNot>(), "Teklif" => Bul<Teklif>(), "Tedarikci" => Bul<Tedarikci>(), "FinansHareket" => Bul<FinansHareket>(), "Odeme" => Bul<Odeme>(), _ => null };
        IActionResult Red() { TempData["Bilgi"] = "Bağlı kaydı veya kalan bakiyeyi kontrol edin. Geri alınmadı."; return RedirectToAction("Gecmis"); }
        if (x == null) return Red();
        if (x is Odeme o)
        {
            var r = db.Rezervasyonlar.Find(o.RezervasyonId);
            if (r == null || r.IptalZamani!=null || r.KalanBakiye < o.Tutar) return Red();
            r.AlinanKapora += o.Tutar;
        }
        if (x is FinansHareket f)
        {
            if (f.MusteriId != null && !db.Musteriler.Any(m => m.Id == f.MusteriId)) return Red();
            if (f.TedarikciId is int t) { var a = db.Tedarikciler.Find(t); if (a == null || a.Bakiye < f.Tutar) return Red(); a.Bakiye -= f.Tutar; }
            if (f.AlacakId is int k) { var a = db.FinansHareketler.Find(k); if (a == null || a.Tutar < f.Tutar) return Red(); a.Tutar -= f.Tutar; }
            if (f.PersonelId is int p)
            {
                var kisi = db.Personeller.Include(y => y.Rezervasyonlar).Single(y => y.Id == p);
                if (db.FinansHareketler.Where(y => y.PersonelId == p).Sum(y => y.Tutar) + f.Tutar > PanelController.Hak(kisi)) return Red();
            }
        }
        db.Entry(x).Property("Silindi").CurrentValue = false; db.SaveChanges(); tx.Commit(); TempData["Bilgi"] = "Kayıt geri alındı."; return RedirectToAction("Gecmis");
    }
}
