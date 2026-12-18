using DugunTakipSistemi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace DugunTakipSistemi.Controllers;

public class TakipController(ApplicationDbContext db): Controller
{
    public static readonly string[] Asamalar=["Planlandı","Çekildi","Düzenleniyor","Albüm baskıda","Teslime hazır","Teslim edildi"];
    public static bool Gecikti(Rezervasyon x)=>x.IptalZamani==null &&
        ((x.KalanBakiye>0 && (x.Vade??x.BaslangicTarihi).Date<DateTime.Today)
        || x.FotografTeslim==null && x.FotografVade<DateTime.Today
        || x.AlbumTeslim==null && x.AlbumVade<DateTime.Today);
    public static bool Yakinda(Rezervasyon x)=>x.IptalZamani==null && x.BaslangicTarihi>=DateTime.Now && x.BaslangicTarihi<DateTime.Today.AddDays(8);

    public IActionResult Index(string? filtre,string? ara,bool excel=false)
    {
        var list=db.Rezervasyonlar.AsNoTracking().Include(x=>x.Musteri).Include(x=>x.Mekan)
            .AsEnumerable().Where(x=>Arama.Eslesir(x.Musteri,ara));
        var rows=list.Where(x=>filtre switch{
            "iptal"=>x.IptalZamani!=null,"geciken"=>Gecikti(x),"hafta"=>Yakinda(x),
            "teslim"=>x.Asama=="Teslim edildi" && x.IptalZamani==null,
            "acik"=>x.IptalZamani==null && (x.Asama!="Teslim edildi" || x.KalanBakiye>0),
            _=>!Asamalar.Contains(filtre) || (x.IptalZamani==null && (x.Asama??"Planlandı")==filtre)
        }).OrderByDescending(Gecikti).ThenBy(x=>x.BaslangicTarihi).ToList();
        if(excel) return File(Excel.Tablo("İş takibi",["Çekim","Müşteri","Telefon","Yer","Durum","Fotoğraf vadesi","Albüm vadesi","Kalan (₺)"],
            rows.Select(x=>new object[]{x.BaslangicTarihi.ToString("dd.MM.yyyy HH:mm"),x.Musteri.AdSoyad,x.Musteri.Telefon??"",x.Mekan?.MekanAdi??"",
                x.IptalZamani!=null?"İptal":x.Asama??"Planlandı",x.FotografVade?.ToString("dd.MM.yyyy")??"",x.AlbumVade?.ToString("dd.MM.yyyy")??"",x.KalanBakiye})),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet","Is-Takibi.xlsx");
        ViewBag.Adlar=db.Musteriler.AsNoTracking().Select(m=>m.AdSoyad).Distinct().OrderBy(a=>a).ToList();
        return View(rows);
    }

    public IActionResult Is(int id)
    {
        var r=db.Rezervasyonlar.AsNoTracking().Include(x=>x.Musteri).Include(x=>x.Mekan).Include(x=>x.Paket).SingleOrDefault(x=>x.Id==id);
        if(r==null)return NotFound();
        ViewBag.Iadeler=db.FinansHareketler.Where(x=>x.IadeRezId==id).OrderByDescending(x=>x.Tarih).ToList();
        return View(r);
    }
    IActionResult Sonuc(int id,string bilgi){TempData["Bilgi"]=bilgi;return RedirectToAction("Is",new{id});}

    [HttpPost]
    public IActionResult Kaydet(int id,string surum,string asama,DateTime? foto,DateTime? album,bool fotoVerildi,bool albumVerildi)
    {
        var r=db.Rezervasyonlar.SingleOrDefault(x=>x.Id==id && x.IptalZamani==null);
        if(r==null)return NotFound();
        if(surum!=KayitSurumu.Kod(r))return Sonuc(id,"Çekim değişti. Güncel bilgileri kontrol edip yeniden kaydedin.");
        if(!ModelState.IsValid || !Asamalar.Contains(asama) || foto?.Date<r.BaslangicTarihi.Date || album?.Date<r.BaslangicTarihi.Date)
            return Sonuc(id,"Teslim planı çekim gününden önce olamaz.");
        if(r.BaslangicTarihi>DateTime.Now && (asama!=Asamalar[0] || fotoVerildi || albumVerildi))
            return Sonuc(id,"Çekim başlamadan tamamlanmış veya teslim edilmiş işaretlenemez.");
        if((albumVerildi || asama=="Albüm baskıda") && album==null)return Sonuc(id,"Albümün planlanan teslim tarihini girin.");
        if(asama==Asamalar[^1]){fotoVerildi=true;albumVerildi=album.HasValue;}
        if(fotoVerildi && (album==null || albumVerildi))asama=Asamalar[^1];
        if(asama==Asamalar[0] && (fotoVerildi || albumVerildi))asama=Asamalar[1];
        r.FotografVade=foto?.Date;r.AlbumVade=album?.Date;
        r.FotografTeslim=fotoVerildi?r.FotografTeslim??DateTime.Now:null;
        r.AlbumTeslim=albumVerildi?r.AlbumTeslim??DateTime.Now:null;
        r.Asama=asama;db.SaveChanges();return Sonuc(id,"Teslim planı kaydedildi.");
    }

    [HttpPost,Authorize(Roles="Admin")]
    public IActionResult Iade(int id,string neden,decimal? tutar,string kanal,decimal? onceki,decimal? tahsilat)
    {
        using var tx=db.Database.BeginTransaction(IsolationLevel.Serializable);
        var r=db.Rezervasyonlar.SingleOrDefault(x=>x.Id==id);
        if(r==null)return NotFound();
        var eski=db.FinansHareketler.Where(x=>x.IadeRezId==id).Sum(x=>x.Tutar);
        if(!ModelState.IsValid || r.IptalZamani!=null || eski!=onceki || r.AlinanKapora!=tahsilat ||
           tutar is null or <=0 || tutar>r.AlinanKapora || decimal.Round(tutar.Value,2)!=tutar ||
           string.IsNullOrWhiteSpace(neden) || neden.Length>300 || kanal is not ("Nakit" or "Banka" or "Kredi Kartı") ||
           db.Odemeler.Where(x=>x.RezervasyonId==id).Sum(x=>x.Tutar)!=r.AlinanKapora+eski)
            return Sonuc(id,"İade kaydedilmedi. Güncel tahsilatı, tutarı ve nedeni kontrol edin.");
        r.AlinanKapora-=tutar.Value;
        db.Add(new FinansHareket{Tur="Gider",Kategori="İade",Tutar=tutar.Value,Tarih=DateTime.Now,
            Aciklama=$"Çekim #{id} iadesi · {neden.Trim()}",Yontem=kanal,MusteriId=r.MusteriId,IadeRezId=id});
        db.SaveChanges();tx.Commit();
        return Sonuc(id,$"{tutar.Value:N2} ₺ iade kaydedildi. Çekim devam ediyor. Kalan borç {r.KalanBakiye:N2} ₺.");
    }

    [HttpPost,Authorize(Roles="Admin")]
    public IActionResult Iptal(int id,string neden,decimal? tutar,string kanal,bool iptal,decimal? onceki)
    {
        using var tx=db.Database.BeginTransaction(IsolationLevel.Serializable);
        var r=db.Rezervasyonlar.Include(x=>x.Odemeler).Include(x=>x.Musteri).Include(x=>x.Personeller).SingleOrDefault(x=>x.Id==id);
        if(r==null)return NotFound();
        var eski=db.FinansHareketler.Where(x=>x.IadeRezId==id).Sum(x=>x.Tutar);
        // Aktif çekimde net tahsilat, iptal arşivinde ilk tahsilat toplamı saklanır.
        var brut=r.AlinanKapora+(r.IptalZamani==null?eski:0);
        if(!ModelState.IsValid || iptal!=(r.IptalZamani==null) || onceki!=eski || string.IsNullOrWhiteSpace(neden)
            || tutar is null or <0 || (!iptal && tutar==0) || decimal.Round(tutar.Value,2)!=tutar
            || kanal is not ("Nakit" or "Banka" or "Kredi Kartı")
            || tutar>brut-eski || r.Odemeler.Sum(x=>x.Tutar)!=brut)
            return Sonuc(id,"Kayıt değişmiş olabilir. Tutarı, iade nedenini ve ödeme geçmişini kontrol edin.");
        if(iptal)
        {
            if(r.FotografTeslim!=null || r.AlbumTeslim!=null)return Sonuc(id,"Teslim edilmiş çekim iptal edilemez.");
            if(r.BitisTarihi>DateTime.Now)r.Personeller.Clear();
            r.AlinanKapora=brut;
            r.IptalZamani=DateTime.Now;r.IptalNedeni=neden.Trim();
        }
        if(tutar>0)db.Add(new FinansHareket{Tur="Gider",Kategori="İade",Tutar=tutar.Value,Tarih=DateTime.Now,
            Aciklama=$"Çekim #{id} iadesi · {neden.Trim()}",Yontem=kanal,MusteriId=r.MusteriId,IadeRezId=id});
        db.SaveChanges();tx.Commit();return Sonuc(id,tutar>0?"İade kasaya çıkış olarak kaydedildi.":"Çekim iptal edildi. Ödeme hareketleri korundu.");
    }
}
