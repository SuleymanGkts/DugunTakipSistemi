using DugunTakipSistemi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DugunTakipSistemi.Controllers;

public class CiktiController(ApplicationDbContext db) : Controller
{
    const string Mime = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    [HttpGet]
    public IActionResult Hafta(DateTime? gun, bool excel = false)
    {
        var day = gun?.Date ?? DateTime.Today;
        if (!ModelState.IsValid || day.Year is < 1900 or > 9998) return BadRequest("Geçerli bir gün seçin.");
        var start = day.AddDays(-((int)day.DayOfWeek + 6) % 7);
        var end = start.AddDays(7);
        var list = db.Rezervasyonlar.AsNoTracking().Where(x=>x.IptalZamani==null).Include(x=>x.Musteri).Include(x=>x.Mekan).Include(x=>x.Paket)
            .Where(x=>x.BaslangicTarihi>=start && x.BaslangicTarihi<end).OrderBy(x=>x.BaslangicTarihi).ToList();
        ViewBag.Start = start;
        if (!excel) return View(list);
        return File(Excel.Tablo("Çekimler", ["Tarih","Başlangıç","Bitiş","Müşteri","Telefon","Çekim","Yer","Paket","Not"],
            list.Select(x=>new object[]{x.BaslangicTarihi.ToString("dd.MM.yyyy ddd"), x.BaslangicTarihi.ToString("HH:mm"),
                x.BitisTarihi.ToString("dd.MM HH:mm"),x.Musteri.AdSoyad,x.Musteri.Telefon,x.SozlesmeDetayi??"",x.Mekan?.MekanAdi??"",x.Paket?.PaketAdi??"",x.Notlar??""})),
            Mime,$"Cekimler-{start:yyyy-MM-dd}.xlsx");
    }

    [HttpGet]
    public IActionResult Musteriler()
    {
        var rows = db.Musteriler.AsNoTracking().OrderBy(x=>x.AdSoyad).Select(x=>new {x.AdSoyad,x.Telefon,x.Email,
            Sayi=x.Rezervasyonlar.Count(r=>r.IptalZamani==null)}).ToList();
        return File(Excel.Tablo("Müşteriler",["Ad soyad","Telefon","E-posta","Çekim sayısı"],
            rows.Select(x=>new object[]{x.AdSoyad,x.Telefon,x.Email??"",(decimal)x.Sayi})), Mime,"Musteriler.xlsx");
    }

    [HttpGet]
    public IActionResult Sozlesme(int id)
    {
        var b = db.Belgeler.AsNoTracking().SingleOrDefault(x=>x.Id==id);
        if (b==null) return NotFound();
        List<object[]> rows = [["Belge", b.No],["Sürüm", (decimal)b.Surum],["Tarih", b.Tarih.ToString("dd.MM.yyyy")],["Durum",b.Durum],["Müşteri",b.Ad]];
        void Add(string key,string text)
        {
            foreach (var line in text.ReplaceLineEndings("\n").Split('\n',StringSplitOptions.RemoveEmptyEntries))
            {
                var rest = line;
                while (rest.Length>75)
                {
                    int n = rest.LastIndexOf(' ',74);
                    if (n<=0) n=char.IsHighSurrogate(rest[74])?74:75;
                    rows.Add([key,rest[..n]]); rest=rest[n..].TrimStart(); key="";
                }
                rows.Add([key,rest]); key="";
            }
        }
        Add("Firma",b.Firma); Add("Çekim",b.Bilgi); Add("Koşullar",b.Metin);
        return File(Excel.Tablo("Sözleşme",["Alan","Kayıtlı sözleşme metni"],rows),Mime,$"Sozlesme-{id}.xlsx");
    }
}
