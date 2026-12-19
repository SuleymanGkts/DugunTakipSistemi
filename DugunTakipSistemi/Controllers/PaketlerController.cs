using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using DugunTakipSistemi.Models;
using System.Globalization;
using System.Text.Json;
using System.Data;

namespace DugunTakipSistemi.Controllers;

public class PaketlerController(ApplicationDbContext db) : Controller
{
    public IActionResult Index() => View(db.Paketler.OrderBy(p=>p.PaketAdi).ToList());

    public IActionResult Duzenle(int id=0)
    {
        if(id==0) return View(new Paket{IcerikJson="[]"});
        var p=db.Paketler.Find(id);
        return p==null ? NotFound() : View(p);
    }

    internal static List<PaketKalemi>? Hesapla(string[] ad,string[] fiyat)
    {
        if(ad.Length==0 || ad.Length!=fiyat.Length || ad.Length>300)return null;
        var liste=new List<PaketKalemi>();
        for(int i=0;i<ad.Length;i++)
        {
            var isim=ad[i]?.Trim();
            if(string.IsNullOrEmpty(isim) || isim.Length>160 ||
                !decimal.TryParse(fiyat[i]?.Replace(',','.'),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out var bedel)
                || bedel<0 || bedel>999999999.99m || decimal.Round(bedel,2)!=bedel) return null;
            liste.Add(new(isim,bedel));
        }
        return liste;
    }

    [HttpPost]
    public IActionResult Kaydet(int id,string paketAdi,string[] ad,string[] fiyat,string surum)
    {
        var liste=Hesapla(ad,fiyat);
        if(!ModelState.IsValid || id<0 || string.IsNullOrWhiteSpace(paketAdi) || paketAdi.Length>100 || liste==null)
            return BadRequest("Paket adını ve her hizmetin fiyatını kontrol edin. En az bir hizmet gerekli.");
        using var tx=db.Database.BeginTransaction(IsolationLevel.Serializable);
        var p=id==0 ? new Paket{SureSaat=4} : db.Paketler.SingleOrDefault(x=>x.Id==id);
        if(p==null)return NotFound();
        if(id!=0 && p.Surum()!=surum)return Conflict("Paket başka bir cihazda değişti. Yeniden açın.");
        p.PaketAdi=paketAdi.Trim();
        p.IcerikJson=JsonSerializer.Serialize(liste);
        p.Fiyat=liste.Sum(x=>x.Fiyat);
        if(id==0)db.Add(p);
        db.SaveChanges();tx.Commit();
        return RedirectToAction("Index");
    }

    [HttpPost]
    public IActionResult Sil(int id)
    {
        var p=db.Paketler.Find(id);
        if(p==null)return NotFound();
        if(db.Rezervasyonlar.Any(x=>x.PaketId==id))
            TempData["Bilgi"]="Rezervasyona bağlı paket kaldırılamaz.";
        else {db.Paketler.Remove(p);db.SaveChanges();}
        return RedirectToAction("Index");
    }
}
