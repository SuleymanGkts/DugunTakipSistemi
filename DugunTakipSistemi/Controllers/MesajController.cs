using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using DugunTakipSistemi.Models;
namespace DugunTakipSistemi.Controllers;

public class MesajController(ApplicationDbContext db, SmsAyar ayar,Netgsm sms):Controller
{
    [HttpPost,Authorize(Roles="Admin")]
    public IActionResult Ayarla(string? kod,string? sifre,string? baslik,bool sil)
    {
        if(sil)ayar.Yaz(null);
        else if(string.IsNullOrWhiteSpace(kod) || kod.Contains(':') || string.IsNullOrWhiteSpace(sifre) || string.IsNullOrWhiteSpace(baslik))
            return BadRequest("Abone numarası, API şifresi ve onaylı başlık gerekli.");
        else ayar.Yaz(new(kod.Trim(),sifre,baslik.Trim()));
        TempData["Bilgi"]=sil?"SMS bağlantısı kaldırıldı.":"SMS ayarları kaydedildi. Henüz gönderim yapılmadı.";
        return RedirectToAction("Index","Yonetim");
    }
    [HttpGet]
    public IActionResult Yaz(int id,int? rez,string? tur)
    {
        var m=db.Musteriler.SingleOrDefault(x=>x.Id==id);
        if(m==null)return NotFound();
        var r=db.Rezervasyonlar.Include(x=>x.Mekan).SingleOrDefault(x=>x.Id==rez && x.MusteriId==id && x.IptalZamani==null);
        var metin=r==null?"":tur switch{
            "odeme"=>$"Çekiminiz için kalan tutar {r.KalanBakiye:N2} TL. Son ödeme {(r.Vade??r.BaslangicTarihi):dd.MM.yyyy}.",
            "teslim"=>r.Asama=="Teslime hazır"?"Çekiminiz teslime hazır. Teslim saati için bizimle iletişime geçebilirsiniz.":"Teslim planınızı görüşmek için bizimle iletişime geçebilirsiniz.",
            _ when r.BaslangicTarihi<DateTime.Now=>"Çekiminizin teslim planı için bizimle iletişime geçebilirsiniz.",
            _=>$"Çekim randevunuz {r.BaslangicTarihi:dd.MM.yyyy HH:mm} · {r.Mekan?.MekanAdi}."
        };
        ViewBag.Metin=$"Merhaba {m.AdSoyad}, {metin} {db.Firmalar.First().Unvan}";
        ViewBag.Telefon=Netgsm.Telefon(m.Telefon);
        ViewBag.Rez=r?.Id;
        ViewBag.Sms=ayar.Oku()?.Baslik;
        ViewBag.Gecmis=db.Mesajlar.Where(x=>x.MusteriId==id).OrderByDescending(x=>x.Id).Take(5).ToList();
        return View(m);
    }
    [HttpPost,Authorize(Roles="Admin")]
    public async Task<IActionResult> Gonder(int id,string? mesaj,string? telefon,Guid anahtar,bool onay)
    {
        var h=ayar.Oku();
        var m=db.Musteriler.SingleOrDefault(x=>x.Id==id);
        if(!onay || h==null || m==null || telefon==null || telefon!=Netgsm.Telefon(m.Telefon) ||
            string.IsNullOrWhiteSpace(mesaj) || mesaj.Length>450 || anahtar==Guid.Empty)return BadRequest("Alıcı, mesaj, onay ve SMS ayarlarını kontrol edin.");
        var kayit=new MesajKaydi{Anahtar=anahtar,MusteriId=id,Durum="Gönderim başlatıldı · sağlayıcıdan kontrol edin"};
        using(var tx=db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable)){
            if(db.Mesajlar.Any(x=>x.Anahtar==anahtar || (x.MusteriId==id && x.Zaman>DateTime.Now.AddMinutes(-1)))){
                TempData["Bilgi"]="Yinelenen istek engellendi. Önceki gönderimi kontrol edin.";return RedirectToAction("Yaz",new{id});
            }
            db.Add(kayit);db.SaveChanges();tx.Commit();
        }
        var sonuc=await sms.Gonder(h,telefon,mesaj.Trim());
        kayit.Durum=sonuc.durum;kayit.Gorev=sonuc.gorev;db.SaveChanges();
        TempData["Bilgi"]=kayit.Durum;return RedirectToAction("Yaz",new{id});
    }
}
