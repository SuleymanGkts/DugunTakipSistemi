using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Collections.Generic;
using DugunTakipSistemi.Models;

namespace DugunTakipSistemi.Controllers
{
    public class FinansController : Controller
    {
        private readonly ApplicationDbContext _context;

        public FinansController(ApplicationDbContext context)
        {
            _context = context;
        }

        private string MusteriIsmiFormatla(Musteri? m)
        {
            if (m == null) return "Bilinmeyen Müşteri";
            bool gelinVar = !string.IsNullOrWhiteSpace(m.GelinAdSoyad);
            bool damatVar = !string.IsNullOrWhiteSpace(m.DamatAdSoyad);

            if (gelinVar && damatVar) return $"{m.GelinAdSoyad} & {m.DamatAdSoyad} ({m.AdSoyad})";
            if (gelinVar) return $"{m.GelinAdSoyad} ({m.AdSoyad})";
            if (damatVar) return $"{m.DamatAdSoyad} ({m.AdSoyad})";
            return !string.IsNullOrWhiteSpace(m.AdSoyad) ? m.AdSoyad : "İsimsiz Müşteri";
        }

        public IActionResult Index()
        {
            var rezervasyonlar = _context.Rezervasyonlar.Where(r=>r.IptalZamani==null).Include(r => r.Musteri).Include(r => r.Mekan).ToList();
            var finansHareketler = _context.FinansHareketler.Include(f => f.Musteri).ToList();
            var tedarikciler = _context.Tedarikciler.ToList();

            // 1. ÜST KART HESAPLAMALARI
            var kasa = KasaDefteri.Liste(_context);
            var ozet = KasaDefteri.Topla(kasa);
            ViewBag.Uyumsuz = _context.Rezervasyonlar.Count(r => r.AlinanKapora != r.Odemeler.Sum(o=>o.Tutar) - (r.IptalZamani==null ? _context.FinansHareketler.Where(f=>f.IadeRezId==r.Id).Sum(f=>f.Tutar) : 0)
                || r.AlinanKapora > r.ToplamUcret || r.AlinanKapora < 0);
            decimal rezBekleyen = rezervasyonlar.Sum(r => Math.Max(0, r.ToplamUcret - r.AlinanKapora));
            decimal manuelAlacaklar = finansHareketler.Where(f => f.Tur == "Manuel Alacak").Sum(f => f.Tutar);
            decimal tedarikciBorclari = tedarikciler.Sum(t => t.Bakiye);

            ViewBag.ToplamRezervasyon = rezervasyonlar.Count;
            ViewBag.ToplamGelir = ozet.Gelir;
            ViewBag.BekleyenOdemeler = rezBekleyen + manuelAlacaklar;
            ViewBag.ToplamGider = ozet.Gider;
            ViewBag.TedarikciBorclari = tedarikciBorclari;
            ViewBag.NetHareket = ozet.Net;

            // 2. MÜŞTERİDEN ALINACAK BORÇLAR LİSTESİ
            var musteriBorcListesi = rezervasyonlar
                .Where(r => r.Musteri != null)
                .GroupBy(r => r.Musteri)
                .Select(g => new
                {
                    MusteriId = g.Key.Id,
                    AdSoyad = g.Key.AdSoyad,
                    GorunenIsim = MusteriIsmiFormatla(g.Key),
                    Telefon = g.Key.Telefon ?? "-",
                    ToplamBorc = g.Sum(x => x.ToplamUcret),
                    Odenen = g.Sum(x => x.AlinanKapora),
                    Kalan = g.Sum(x => Math.Max(0, x.ToplamUcret - x.AlinanKapora))
                })
                .OrderByDescending(x => x.Kalan)
                .ToList();

            ViewBag.MusteriBorclari = musteriBorcListesi;
            ViewBag.TumMusteriler = _context.Musteriler.ToList();
            ViewBag.Tedarikciler = tedarikciler.OrderByDescending(t => t.Bakiye).ToList();
            ViewBag.ManuelAlacaklar = finansHareketler.Where(f => f.Tur == "Manuel Alacak" && f.Tutar > 0).OrderByDescending(f => f.Tarih).ToList();

            ViewBag.SonHareketler = kasa.Take(30).Select(x=>new
            {
                x.Id,x.Tarih,x.Tutar, Silinebilir=x.Kategori!="İade", IsMusteri=x.Odeme, IsPositive=x.Tur=="Gelir",
                Tur=x.Odeme?"Müşteri Tahsilatı":x.Tur, Yontem=x.Kanal,
                Baslik=string.IsNullOrWhiteSpace(x.Ad)?x.Aciklama:x.Ad+" · "+x.Aciklama,
                DetayBilgi=x.Kategori+" · "+x.Kanal+" · "+x.Aciklama
            }).ToList();
            return View();
        }

        // --- DÖNEM ÖZETİ (GÜNLÜK / AYLIK / YILLIK + DÖNEM HAREKETLERİ) ---
        [HttpGet]
        public IActionResult GetDonemOzeti(string tip, int? yil, int? ay, DateTime? gun)
        {
            DateTime baslangic;
            DateTime bitis;
            string donemAciklama = "";

            int seciliYil = yil ?? DateTime.Today.Year;
            int seciliAy = ay ?? DateTime.Today.Month;
            if (!ModelState.IsValid || gun?.Year==9999 || seciliYil is < 1 or > 9998 || seciliAy is < 1 or > 12) return BadRequest();

            if (tip == "Gunluk")
            {
                baslangic = gun.HasValue ? gun.Value.Date : DateTime.Today;
                bitis = baslangic.AddDays(1);
                donemAciklama = baslangic.ToString("dd.MM.yyyy") + " Günlük Özeti";
            }
            else if (tip == "Yillik")
            {
                baslangic = new DateTime(seciliYil, 1, 1);
                bitis = baslangic.AddYears(1);
                donemAciklama = seciliYil + " Yılı Genel Özeti";
            }
            else // Aylık
            {
                baslangic = new DateTime(seciliYil, seciliAy, 1);
                bitis = baslangic.AddMonths(1);
                string[] aylar = { "", "Ocak", "Şubat", "Mart", "Nisan", "Mayıs", "Haziran", "Temmuz", "Ağustos", "Eylül", "Ekim", "Kasım", "Aralık" };
                donemAciklama = $"{aylar[seciliAy]} {seciliYil} Dönem Özeti";
            }

            var rows=KasaDefteri.Liste(_context,baslangic,bitis);
            var totals=KasaDefteri.Topla(rows);
            return Json(new
            {
                ilk=baslangic.ToString("yyyy-MM-dd"),son=bitis.AddDays(-1).ToString("yyyy-MM-dd"),
                gelir=totals.Gelir.ToString("N2"),gider=totals.Gider.ToString("N2"),net=totals.Net.ToString("N2"),
                isPositive=totals.Net>=0, aciklama=donemAciklama, islemSayisi=rows.Count,
                hareketler=rows.Select(x=>new {
                    tarih=x.Tarih.ToString("dd.MM.yyyy HH:mm"),
                    baslik=string.IsNullOrEmpty(x.Ad)?x.Aciklama:x.Ad+" · "+x.Aciklama,
                    tur=x.Kategori+" · "+x.Kanal, tutar=x.Tutar.ToString("N2"),isPositive=x.Tur=="Gelir"
                })
            });
        }

        // --- GELİR / GİDER / BORÇ EKLEME ---
        [HttpPost]
        public IActionResult FinansIslemEkle(string tur, decimal tutar, string aciklama, DateTime tarih, int? musteriId, string muhatapIsim)
        {
            if (tur is not ("Gider" or "Ek Gelir" or "Manuel Alacak")) return BadRequest();
            if (tutar <= 0) return Json(new { success = false, mesaj = "Tutar 0'dan büyük olmalıdır." });
            if (string.IsNullOrWhiteSpace(aciklama)) return Json(new { success = false, mesaj = "Açıklama alanı zorunludur." });

            if (tarih == default || (tur!="Manuel Alacak" && tarih.Date>DateTime.Today) || musteriId is > 0 && !_context.Musteriler.Any(m=>m.Id==musteriId))
                return Json(new {success=false, mesaj="Geçerli bir tarih ve müşteri seçin."});
            if (musteriId<=0) musteriId=null;
            var islemTarihi = tarih.Date == DateTime.Today ? DateTime.Now : tarih;

            _context.FinansHareketler.Add(new FinansHareket
            {
                Tur = tur,
                Tutar = tutar,
                Aciklama = aciklama,
                Tarih = islemTarihi,
                MusteriId = musteriId,
                MuhatapIsim = muhatapIsim
            });
            _context.SaveChanges();
            return Json(new { success = true });
        }

        // --- DIŞARIDAN EKLENEN ALACAĞI TAHSİL ETME ---
        [HttpPost]
        public IActionResult ManuelAlacakTahsilEt(int id, decimal tutar, string yontem)
        {
            var alacak = _context.FinansHareketler.Include(f => f.Musteri).FirstOrDefault(f => f.Id == id && f.Tur == "Manuel Alacak");
            if (alacak == null || tutar <= 0 || tutar > alacak.Tutar) return Json(new { success = false, mesaj = "Geçersiz işlem." });

            var muhatap = alacak.MusteriId.HasValue && alacak.Musteri != null ? alacak.Musteri.AdSoyad : alacak.MuhatapIsim;

            // Kasaya Ek Gelir (Tahsilat) olarak sokuyoruz
            _context.FinansHareketler.Add(new FinansHareket
            {
                Tur = "Ek Gelir",
                Tutar = tutar,
                AlacakId = alacak.Id,
                Kategori = "Alacak tahsilatı",
                Yontem = yontem,
                Aciklama = $"Alacak Tahsilatı ({yontem}): {alacak.Aciklama}",
                Tarih = DateTime.Now,
                MusteriId = alacak.MusteriId,
                MuhatapIsim = muhatap
            });

            alacak.Tutar -= tutar; // Kısmi ödeme düştü

            _context.SaveChanges();
            return Json(new { success = true });
        }

        // --- TEDARİKÇİ İŞLEMLERİ ---
        [HttpPost]
        public IActionResult TedarikciEkle(string ad, string telefon, string sektor, decimal bakiye)
        {
            if (bakiye < 0 || string.IsNullOrWhiteSpace(ad)) return Json(new { success = false, mesaj = "Firma/Kişi adı zorunludur." });
            _context.Tedarikciler.Add(new Tedarikci { Ad = ad, Telefon = telefon, Sektor = sektor, Bakiye = bakiye });
            _context.SaveChanges();
            return Json(new { success = true });
        }

        [HttpPost]
        public IActionResult TedarikciOdemeYap(int tedarikciId, decimal tutar, string aciklama, string? yontem)
        {
            var t = _context.Tedarikciler.Find(tedarikciId);
            if (t != null && tutar > 0)
            {
                if (tutar > t.Bakiye) return Json(new { success = false, mesaj = "Ödeme tedarikçi borcunu aşıyor." });
                t.Bakiye -= tutar;
                _context.FinansHareketler.Add(new FinansHareket
                {
                    Tur = "Gider",
                    TedarikciId = t.Id,
                    Kategori = "Tedarikçi",
                    Yontem = yontem ?? "Nakit",
                    Tutar = tutar,
                    Aciklama = string.IsNullOrWhiteSpace(aciklama) ? $"Tedarikçi Ödemesi" : $"Tedarikçi Ödemesi: {aciklama}",
                    MuhatapIsim = t.Ad,
                    Tarih = DateTime.Now
                });
                _context.SaveChanges();
                return Json(new { success = true });
            }
            return Json(new { success = false });
        }

        [HttpPost]
        public IActionResult TedarikciSil(int id)
        {
            var t = _context.Tedarikciler.Find(id);
            if (t != null && (t.Bakiye != 0 || _context.FinansHareketler.Any(f => f.TedarikciId == id))) return Json(new { success = false, mesaj = "Bakiyesi veya işlemi bulunan tedarikçi silinemez." });
            if (t != null) { _context.Tedarikciler.Remove(t); _context.SaveChanges(); return Json(new { success = true }); }
            return Json(new { success = false });
        }

        // --- MÜŞTERİDEN BORÇ TAHSİLATI ---
        [HttpPost]
        public IActionResult OdemeAl(int musteriId, decimal tutar, string yontem, string aciklama)
        {
            using var tx = _context.Database.BeginTransaction(System.Data.IsolationLevel.Serializable);
            var rezler = _context.Rezervasyonlar
                .Where(r => r.IptalZamani==null && r.MusteriId == musteriId && r.ToplamUcret > r.AlinanKapora)
                .OrderBy(r => r.Vade ?? r.BaslangicTarihi).ThenBy(r => r.Id)
                .ToList();

            if (!rezler.Any() || tutar <= 0)
                return Json(new { success = false, mesaj = "Müşterinin bekleyen borcu bulunamadı veya geçersiz tutar girildi." });

            if (tutar > rezler.Sum(x => x.ToplamUcret - x.AlinanKapora))
                return Json(new { success = false, mesaj = "Tutar toplam borcu aşıyor." });
            var refNo = Guid.NewGuid().ToString("N");
            foreach (var hedefRez in rezler)
            {
                var pay = Math.Min(tutar, hedefRez.ToplamUcret - hedefRez.AlinanKapora);
                if (pay <= 0) break;
                hedefRez.AlinanKapora += pay;
                _context.Odemeler.Add(new Odeme
                {
                    RezervasyonId = hedefRez.Id,
                    Tutar = pay,
                    Referans = refNo,
                    IslemTuru = string.IsNullOrWhiteSpace(aciklama) ? "Borç Tahsilatı" : aciklama,
                    OdemeYontemi = yontem ?? "Nakit",
                    Tarih = DateTime.Now
                });
                tutar -= pay;
            }
            _context.SaveChanges(); tx.Commit();
            return Json(new { success = true });
        }

        // --- HAREKET SİLME ---
        [HttpPost]
        [Microsoft.AspNetCore.Authorization.Authorize(Roles = "Admin")]
        public IActionResult HareketSil(int id, bool isMusteri)
        {
            if (isMusteri)
            {
                var o = _context.Odemeler.Include(x => x.Rezervasyon).FirstOrDefault(x => x.Id == id);
                if (o != null)
                {
                    if (o.Rezervasyon == null || o.Rezervasyon.IptalZamani!=null || o.Rezervasyon.AlinanKapora < o.Tutar ||
                        o.Rezervasyon.AlinanKapora + _context.FinansHareketler.Where(f=>f.IadeRezId==o.RezervasyonId).Sum(f=>f.Tutar) != _context.Odemeler.Where(p=>p.RezervasyonId==o.RezervasyonId).Sum(p=>p.Tutar))
                        return Json(new {success=false, mesaj="Ödeme geçmişi ile çekim bakiyesi uyuşmuyor. Silme durduruldu."});
                    o.Rezervasyon.AlinanKapora -= o.Tutar;
                    _context.Odemeler.Remove(o);
                    _context.SaveChanges();
                    return Json(new { success = true });
                }
            }
            else
            {
                var f = _context.FinansHareketler.Find(id);
                if (f != null)
                {
                    if (f.IadeRezId!=null || (f.TedarikciId == null && f.Aciklama.StartsWith("Tedarikçi Ödemesi")) || (f.AlacakId == null && f.Aciklama.StartsWith("Alacak Tahsilatı")) || (f.Tur == "Manuel Alacak" && _context.FinansHareketler.Any(a => a.AlacakId == f.Id)))
                        return Json(new { success = false, mesaj = "Bağlantılı veya eski kaydı silmeden önce bakiyeyi kontrol edin. Otomatik silme durduruldu." });
                    if (f.TedarikciId is int tid) _context.Tedarikciler.Single(t => t.Id == tid).Bakiye += f.Tutar;
                    if (f.AlacakId is int aid) _context.FinansHareketler.Single(t => t.Id == aid).Tutar += f.Tutar;
                }
                if (f != null)
                {
                    _context.FinansHareketler.Remove(f);
                    _context.SaveChanges();
                    return Json(new { success = true });
                }
            }
            return Json(new { success = false });
        }
    }
}