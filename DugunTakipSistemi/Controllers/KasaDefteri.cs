using DugunTakipSistemi.Models;
using Microsoft.EntityFrameworkCore;

namespace DugunTakipSistemi.Controllers;

public record KasaToplami(decimal Gelir, decimal Gider)
{
    public decimal Net => Gelir - Gider;
}

public static class KasaDefteri
{
    public static string Kanal(string? value) => value?.Trim() switch
    {
        null or "" => "Belirtilmedi",
        "Havale" or "Havale/EFT" or "Havale / EFT" or "EFT" or "Banka Havalesi" => "Banka",
        var k => k
    };

    public static KasaToplami Topla(IEnumerable<Satir> rows)
    {
        decimal gelir=0, gider=0;
        foreach(var row in rows)
        {
            if(row.Tur=="Gelir") gelir+=row.Tutar;
            else if(row.Tur=="Gider") gider+=row.Tutar;
            else throw new InvalidOperationException("Bilinmeyen kasa hareketi.");
        }
        return new(gelir,gider);
    }

    // Başlangıç dahil, bitiş hariç. Alacak ve borç bakiyeleri para hareketi değildir.
    public static List<Satir> Liste(ApplicationDbContext db, DateTime? ilk=null, DateTime? bitis=null, string tur="Kasa")
    {
        var rows=new List<Satir>();
        if(tur!="Gider")
        {
            var payments=db.Odemeler.AsNoTracking()
                .Where(x=>(ilk==null || x.Tarih>=ilk) && (bitis==null || x.Tarih<bitis))
                .Select(x=>new {x.Id,x.Tarih,x.Rezervasyon.Musteri.AdSoyad,x.IslemTuru,x.OdemeYontemi,x.Tutar});
            rows.AddRange(payments.AsEnumerable().Select(x=>new Satir(x.Id,x.Tarih,"Gelir","Rezervasyon",
                x.AdSoyad,x.IslemTuru,Kanal(x.OdemeYontemi),x.Tutar,null,false,true)));
        }
        var items=db.FinansHareketler.AsNoTracking().Include(x=>x.Musteri)
            .Where(x=>(x.Tur=="Gider" || x.Tur=="Ek Gelir") &&
                (tur=="Kasa" || x.Tur==(tur=="Gelir"?"Ek Gelir":"Gider")) &&
                (ilk==null || x.Tarih>=ilk) && (bitis==null || x.Tarih<bitis));
        rows.AddRange(items.AsEnumerable().Select(x=>new Satir(x.Id,x.Tarih,x.Tur=="Gider"?"Gider":"Gelir",
            x.Kategori??"Diğer",x.Musteri?.AdSoyad??x.MuhatapIsim??"",x.Aciklama,Kanal(x.Yontem),x.Tutar,x.DosyaId,Serbest(x),false)));
        return rows.OrderByDescending(x=>x.Tarih).ThenByDescending(x=>x.Id).ThenBy(x=>x.Odeme).ToList();
    }

    public static bool Serbest(FinansHareket f) => f.IadeRezId==null && f.TedarikciId==null && f.PersonelId==null && f.AlacakId==null
        && !f.Aciklama.StartsWith("Tedarikçi Ödemesi") && !f.Aciklama.StartsWith("Alacak Tahsilatı");
}
