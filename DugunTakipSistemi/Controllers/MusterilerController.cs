using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DugunTakipSistemi.Models;
using System.Linq;

namespace DugunTakipSistemi.Controllers
{
    public class MusterilerController : Controller
    {
        private readonly ApplicationDbContext _context;

        public MusterilerController(ApplicationDbContext context)
        {
            _context = context;
        }

        public IActionResult Index(string aramaParametresi, int? seciliMusteriId)
        {
            var sorgu = _context.Musteriler
                .Include(m => m.Rezervasyonlar)
                    .ThenInclude(r => r.Mekan)
                .Include(m => m.Rezervasyonlar)
                    .ThenInclude(r => r.Paket)
                .AsQueryable();

            var musteriler = sorgu.OrderByDescending(m => m.Id).AsEnumerable().Where(m => Arama.Eslesir(m, aramaParametresi)).ToList();

            ViewBag.EkAlacaklar = _context.FinansHareketler.AsNoTracking()
                .Where(x=>x.Tur=="Manuel Alacak" && x.MusteriId!=null)
                .GroupBy(x=>x.MusteriId!.Value).Select(g=>new {Id=g.Key, Tutar=g.Sum(x=>x.Tutar)})
                .ToDictionary(x=>x.Id,x=>x.Tutar);
            ViewBag.Arama = aramaParametresi;
            ViewBag.SeciliMusteriId = seciliMusteriId;

            return View(musteriler);
        }

        // YENİ MÜŞTERİ EKLEME İŞLEMİ
        [HttpPost]
        public IActionResult Ekle([Bind("AdSoyad,Telefon,Email,Adres,GelinAdSoyad,GelinTelefon,GelinTC,GelinAdres,DamatAdSoyad,DamatTelefon,DamatTC,DamatAdres,Notlar")] Musteri yeniMusteri)
        {
            if (yeniMusteri != null && !string.IsNullOrWhiteSpace(yeniMusteri.Telefon) && !string.IsNullOrWhiteSpace(yeniMusteri.AdSoyad))
            {
                _context.Musteriler.Add(yeniMusteri);
                _context.SaveChanges();
            }
            return RedirectToAction("Index");
        }

        // MÜŞTERİ GÜNCELLEME İŞLEMİ
        [HttpPost]
        public IActionResult Guncelle(Musteri guncelVeri)
        {
            var musteri = _context.Musteriler.Find(guncelVeri.Id);
            if (musteri != null && !string.IsNullOrWhiteSpace(guncelVeri.AdSoyad) && !string.IsNullOrWhiteSpace(guncelVeri.Telefon))
            {
                musteri.AdSoyad = guncelVeri.AdSoyad;
                musteri.Telefon = guncelVeri.Telefon;
                musteri.Email = guncelVeri.Email;
                musteri.Adres = guncelVeri.Adres;
                musteri.GelinAdSoyad = guncelVeri.GelinAdSoyad;
                musteri.GelinTelefon = guncelVeri.GelinTelefon;
                musteri.GelinTC = guncelVeri.GelinTC;
                musteri.DamatAdSoyad = guncelVeri.DamatAdSoyad;
                musteri.DamatTelefon = guncelVeri.DamatTelefon;
                musteri.DamatTC = guncelVeri.DamatTC;
                musteri.Notlar = guncelVeri.Notlar;

                _context.SaveChanges();
            }
            return RedirectToAction("Index");
        }

        // MÜŞTERİ SİLME İŞLEMİ
        [HttpPost]
        public IActionResult Sil(int id)
        {
            var musteri = _context.Musteriler
                .Include(m => m.Rezervasyonlar)
                .FirstOrDefault(m => m.Id == id);

            if (musteri != null)
            {
                if(musteri.Rezervasyonlar.Any()||_context.FinansHareketler.Any(x=>x.MusteriId==id)){
                    TempData["Bilgi"]="Rezervasyonu veya finans kaydı olan müşteri silinemez.";return RedirectToAction("Index");
                }
                _context.Musteriler.Remove(musteri);
                _context.SaveChanges();
            }
            return RedirectToAction("Index");
        }
    }
}