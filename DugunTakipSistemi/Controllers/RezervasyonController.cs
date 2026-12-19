using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using DugunTakipSistemi.Models;

namespace DugunTakipSistemi.Controllers
{
    public class RezervasyonDTO
    {
        public int? RezervasyonId { get; set; }
        public int? MusteriId { get; set; }

        public string AnaAdSoyad { get; set; } = string.Empty;
        public string AnaTelefon { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string? Adres { get; set; }

        public string? GelinAd { get; set; }
        public string? DamatAd { get; set; }
        public string? GelinTC { get; set; }
        public string? DamatTC { get; set; }
        public string? GelinTel { get; set; }
        public string? DamatTel { get; set; }
        public string? GelinAdres { get; set; }
        public string? DamatAdres { get; set; }

        public DateTime Baslangic { get; set; }
        public DateTime Bitis { get; set; }

        public int MekanId { get; set; }
        public string? MekanAdi { get; set; }
        public int? PaketId { get; set; }
        public int[]? Hizmetler { get; set; }
        public string? PaketKodu { get; set; }
        public decimal PaketFiyati { get; set; }
        public string? Surum {get;set;}
        public decimal? OncekiTahsilat { get; set; }
        public decimal Kapora { get; set; }
        public string KaporaKanali { get; set; } = "Nakit";
        public string? Notlar { get; set; }
        public int? TeklifId { get; set; }
        public DateTime? Vade { get; set; }
        public string? IslemTuru { get; set; }
    }

    public class RezervasyonController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;

        public RezervasyonController(ApplicationDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        private string TakvimBaslikOlustur(Musteri m)
        {
            if (m == null) return "İsimsiz Kayıt";
            bool gelinVar = !string.IsNullOrWhiteSpace(m.GelinAdSoyad);
            bool damatVar = !string.IsNullOrWhiteSpace(m.DamatAdSoyad);

            if (gelinVar && damatVar) return $"{m.GelinAdSoyad} & {m.DamatAdSoyad}";
            if (!string.IsNullOrWhiteSpace(m.GelinAdSoyad)) return m.GelinAdSoyad;
            if (!string.IsNullOrWhiteSpace(m.DamatAdSoyad)) return m.DamatAdSoyad;
            return !string.IsNullOrWhiteSpace(m.AdSoyad) ? m.AdSoyad : "İsimsiz Kayıt";
        }

        public IActionResult Index(int? seciliRezId)
        {
            ViewBag.Musteriler = _context.Musteriler.AsNoTracking().OrderBy(m => m.AdSoyad).Select(m => new { m.Id, m.AdSoyad, m.Telefon }).ToList();
            ViewBag.Paketler = _context.Paketler.ToList();
            ViewBag.Mekanlar = _context.Mekanlar.ToList();
            ViewBag.SeciliRezId = seciliRezId;
            return View();
        }

        [HttpPost]
        public IActionResult Kaydet([FromBody] RezervasyonDTO veri)
        {
            if (!ModelState.IsValid || veri == null || decimal.Round(veri.Kapora, 2) != veri.Kapora || decimal.Round(veri.PaketFiyati, 2) != veri.PaketFiyati) return Json(new { success = false, mesaj = "Sisteme veri ulaşmadı." });

            if (!string.IsNullOrWhiteSpace(veri.GelinTC) && veri.GelinTC.Trim().Length != 11)
                return Json(new { success = false, mesaj = "Gelin T.C. Kimlik Numarası 11 haneli olmalıdır!" });

            if (!string.IsNullOrWhiteSpace(veri.DamatTC) && veri.DamatTC.Trim().Length != 11)
                return Json(new { success = false, mesaj = "Damat T.C. Kimlik Numarası 11 haneli olmalıdır!" });

            try
            {
                if (veri.Bitis <= veri.Baslangic) return Json(new { success = false, mesaj = "Bitiş başlangıçtan sonra olmalı." });

                if (veri.Baslangic == default || string.IsNullOrWhiteSpace(veri.AnaAdSoyad) || string.IsNullOrWhiteSpace(veri.AnaTelefon) || string.IsNullOrWhiteSpace(veri.MekanAdi) || veri.Kapora < 0 || veri.Kapora > veri.PaketFiyati)
                    return Json(new { success = false, mesaj = "İsim, telefon, tarih, çekim yeri ve ödeme bilgilerini kontrol edin." });
                using var tx = _context.Database.BeginTransaction(System.Data.IsolationLevel.Serializable);
                if (veri.RezervasyonId>0 && _context.Rezervasyonlar.Any(x=>x.Id==veri.RezervasyonId &&
                    (x.IptalZamani!=null || x.FotografVade<veri.Baslangic.Date || x.AlbumVade<veri.Baslangic.Date ||
                    ((x.Asama!=null && x.Asama!="Planlandı") && x.BaslangicTarihi!=veri.Baslangic))))
                    return Json(new {success=false,mesaj="İptal, teslim tarihi veya çekim aşamasını kontrol edin."});
                if (veri.Baslangic < DateTime.Now &&
                    !_context.Rezervasyonlar.Any(r => r.Id == veri.RezervasyonId && r.BaslangicTarihi == veri.Baslangic && r.BitisTarihi == veri.Bitis))
                    return Json(new { success = false, mesaj = "Geçmiş bir saate çekim eklenemez veya taşınamaz." });
                string? secimJson = null;
                if (veri.PaketId > 0)
                {
                    var paket = _context.Paketler.SingleOrDefault(p=>p.Id==veri.PaketId);
                    if (paket == null) return Json(new {success=false, mesaj="Paket bulunamadı."});
                    var eski = veri.RezervasyonId > 0 ? _context.Rezervasyonlar.AsNoTracking()
                        .SingleOrDefault(r=>r.Id==veri.RezervasyonId && r.PaketId==veri.PaketId) : null;
                    var kayit = eski == null ? null : CekimPaketi.Oku(eski);
                    // İçeriği kayıtlı olmayan eski anlaşmanın bedeli değişmeden korunabilir.
                    if (!(eski != null && kayit == null && veri.PaketKodu == null &&
                        veri.Hizmetler == null && eski.ToplamUcret == veri.PaketFiyati))
                    {
                        var kaynak = (kayit ?? CekimPaketi.Katalog(paket))
                            .EkleriGetir(paket.Id, _context.Paketler.AsNoTracking().ToList());
                        if (kaynak.Kod()!=veri.PaketKodu ||
                            (secimJson=kaynak.Sec(veri.Hizmetler,veri.PaketFiyati))==null)
                            return Json(new {success=false, mesaj="Paket içeriği veya tutarı değişti. Sayfayı yenileyip seçimi kontrol edin."});
                    }
                }
                if (veri.RezervasyonId > 0 && _context.Rezervasyonlar.Any(r => r.Id == veri.RezervasyonId &&
                    r.Personeller.Any(p => p.Rezervasyonlar.Any(x => x.IptalZamani==null && x.Id != r.Id && x.BaslangicTarihi < veri.Bitis && x.BitisTarihi > veri.Baslangic))))
                    return Json(new { success = false, mesaj = "Atanan personelin bu saatte başka bir çekimi var." });
                if (veri.TeklifId is int teklif && (!_context.Teklifler.Any(t => t.Id == teklif) || _context.Rezervasyonlar.Any(r => r.TeklifId == teklif)))
                    return Json(new { success = false, mesaj = "Teklif bulunamadı veya daha önce rezervasyona dönüştürüldü." });
                string girilenMekanAdi = string.IsNullOrWhiteSpace(veri.MekanAdi) ? "Belirtilmedi" : veri.MekanAdi.Trim();
                var mevcutMekan = _context.Mekanlar.FirstOrDefault(m => m.MekanAdi.ToLower() == girilenMekanAdi.ToLower());
                if (mevcutMekan == null)
                {
                    mevcutMekan = new Mekan { MekanAdi = girilenMekanAdi };
                    _context.Mekanlar.Add(mevcutMekan);
                    _context.SaveChanges();
                }
                veri.MekanId = mevcutMekan.Id;

                if (_context.Rezervasyonlar.Any(r => r.IptalZamani==null && r.MekanId == veri.MekanId && r.Id != (veri.RezervasyonId ?? 0) && r.BaslangicTarihi < veri.Bitis && r.BitisTarihi > veri.Baslangic))
                    return Json(new { success = false, mesaj = "Bu çekim yeri seçilen saatlerde dolu." });
                Musteri? musteri = null;

                if (veri.RezervasyonId.HasValue && veri.RezervasyonId > 0)
                {
                    var mevcutRez = _context.Rezervasyonlar.AsNoTracking().FirstOrDefault(r => r.Id == veri.RezervasyonId.Value);
                    if (mevcutRez != null)
                    {
                        musteri = _context.Musteriler.Find(mevcutRez.MusteriId);
                    }
                }
                else if (veri.MusteriId.HasValue && veri.MusteriId > 0)
                {
                    musteri = _context.Musteriler.Find(veri.MusteriId.Value);
                    if (musteri == null) return Json(new { success = false, mesaj = "Müşteri bulunamadı." });
                }

                if (musteri != null)
                {
                    musteri.AdSoyad = veri.AnaAdSoyad;
                    musteri.Telefon = veri.AnaTelefon;
                    if (veri.Adres != null) musteri.Adres = veri.Adres;
                    musteri.Email = veri.Email; // GÜNCELLENDİ: E-posta doğrudan güncelleniyor
                    musteri.GelinAdSoyad = veri.GelinAd;
                    musteri.DamatAdSoyad = veri.DamatAd;
                    musteri.GelinTC = veri.GelinTC;
                    musteri.DamatTC = veri.DamatTC;
                    musteri.GelinTelefon = veri.GelinTel;
                    musteri.DamatTelefon = veri.DamatTel;
                    musteri.GelinAdres = veri.GelinAdres;
                    musteri.DamatAdres = veri.DamatAdres;
                    _context.SaveChanges();
                }
                else
                {
                    musteri = new Musteri
                    {
                        AdSoyad = veri.AnaAdSoyad,
                        Telefon = veri.AnaTelefon,
                        Email = veri.Email,
                        Adres = veri.Adres,
                        GelinAdSoyad = veri.GelinAd,
                        DamatAdSoyad = veri.DamatAd,
                        GelinTC = veri.GelinTC,
                        DamatTC = veri.DamatTC,
                        GelinTelefon = veri.GelinTel,
                        DamatTelefon = veri.DamatTel,
                        GelinAdres = veri.GelinAdres,
                        DamatAdres = veri.DamatAdres
                    };
                    _context.Musteriler.Add(musteri);
                    _context.SaveChanges();
                }

                Rezervasyon? rezervasyon;

                if (veri.RezervasyonId.HasValue && veri.RezervasyonId > 0)
                {
                    rezervasyon = _context.Rezervasyonlar.Include(r => r.Odemeler).FirstOrDefault(r => r.Id == veri.RezervasyonId);
                    if (rezervasyon == null) return Json(new { success = false, mesaj = "Rezervasyon bulunamadı!" });

                    if (veri.Surum!=KayitSurumu.Kod(rezervasyon))
                        return Json(new {success=false,mesaj="Çekim başka bir oturumda güncellendi. Kaydı yeniden açın."});
                    var iade=_context.FinansHareketler.Where(f=>f.IadeRezId==rezervasyon.Id).Sum(f=>f.Tutar);
                    if (iade>0 && veri.OncekiTahsilat!=rezervasyon.AlinanKapora)
                        return Json(new {success=false,mesaj="İade sonrası tahsilat değişti. Çekimi yeniden açın."});
                    if (rezervasyon.AlinanKapora+iade != rezervasyon.Odemeler.Sum(o=>o.Tutar))
                        return Json(new {success=false, mesaj="Ödeme geçmişiyle tahsilat toplamı uyuşmuyor."});
                    if (veri.Kapora < rezervasyon.AlinanKapora) return Json(new { success = false, mesaj = "Para iadesi için İş takibi ekranından çekimi açın." });
                    rezervasyon.BaslangicTarihi = veri.Baslangic;
                    rezervasyon.SozlesmeDetayi = veri.IslemTuru?.Trim();
                    rezervasyon.Vade = veri.Vade;
                    rezervasyon.BitisTarihi = veri.Bitis;
                    rezervasyon.MekanId = veri.MekanId;
                    rezervasyon.PaketId = (veri.PaketId.HasValue && veri.PaketId > 0) ? veri.PaketId : null;
                    rezervasyon.PaketSecimiJson = secimJson;
                    rezervasyon.ToplamUcret = veri.PaketFiyati;
                    rezervasyon.Notlar = veri.Notlar;

                    if (veri.Kapora > rezervasyon.AlinanKapora)
                    {
                        decimal fark = veri.Kapora - rezervasyon.AlinanKapora;
                        _context.Odemeler.Add(new Odeme { RezervasyonId = rezervasyon.Id, Tutar = fark, IslemTuru = "Ara Ödeme / Kapora İlavesi", OdemeYontemi = KasaDefteri.Kanal(veri.KaporaKanali), Tarih = DateTime.Now });
                        rezervasyon.AlinanKapora = veri.Kapora;
                    }
                }
                else
                {
                    rezervasyon = new Rezervasyon
                    {
                        MusteriId = musteri.Id,
                        TeklifId = veri.TeklifId,
                        Vade = veri.Vade,
                        SozlesmeDetayi = veri.IslemTuru?.Trim(),
                        BaslangicTarihi = veri.Baslangic,
                        BitisTarihi = veri.Bitis,
                        PaketSecimiJson = secimJson,
                        ToplamUcret = veri.PaketFiyati,
                        AlinanKapora = veri.Kapora,
                        MekanId = veri.MekanId,
                        PaketId = (veri.PaketId.HasValue && veri.PaketId > 0) ? veri.PaketId : null,
                        Notlar = veri.Notlar
                    };
                    _context.Rezervasyonlar.Add(rezervasyon);
                    _context.SaveChanges();

                    if (veri.Kapora > 0)
                    {
                        _context.Odemeler.Add(new Odeme { RezervasyonId = rezervasyon.Id, Tutar = veri.Kapora, IslemTuru = "İlk Kapora", OdemeYontemi = KasaDefteri.Kanal(veri.KaporaKanali), Tarih = DateTime.Now });
                    }
                }

                _context.SaveChanges();
                tx.Commit();
                return Json(new { success = true, mesaj = "Kayıt Başarılı!", rezId = rezervasyon.Id });
            }
            catch (DbUpdateException)
            {
                return Json(new { success = false, mesaj = "Kayıt kaydedilemedi. Sayfayı yenileyip tekrar deneyin." });
            }
        }

        [HttpPost]
        public IActionResult NotGuncelle(int id, string not)
        {
            var r = _context.Rezervasyonlar.Find(id);
            if (r != null && r.IptalZamani==null) { r.Notlar = not; _context.SaveChanges(); return Json(new { success = true }); }
            return Json(new { success = false });
        }

        [HttpGet]
        public IActionResult GetRezervasyonlar(DateTime? start, DateTime? end)
        {
            var rezervasyonlar = _context.Rezervasyonlar.AsNoTracking().Where(x=>x.IptalZamani==null)
                .Where(x => (start == null || x.BitisTarihi > start) && (end == null || x.BaslangicTarihi < end))
                .Include(r => r.Musteri)
                .Include(r => r.Mekan)
                .ToList();

            var liste = rezervasyonlar.Select(r =>
            {
                var bitis = r.BitisTarihi <= r.BaslangicTarihi ? r.BaslangicTarihi.AddHours(4) : r.BitisTarihi;
                return new
                {
                    id = r.Id,
                    title = TakvimBaslikOlustur(r.Musteri),
                    start = r.BaslangicTarihi.ToString("yyyy-MM-ddTHH:mm:ss"),
                    end = bitis.ToString("yyyy-MM-ddTHH:mm:ss"),
                    extendedProps = new
                    {
                        islemTuru = r.SozlesmeDetayi ?? "Çekim",
                        mekan = r.Mekan != null ? r.Mekan.MekanAdi : "Belirtilmedi",
                        toplam = r.ToplamUcret,
                        kalan = r.ToplamUcret - r.AlinanKapora
                    }
                };
            }).ToList();

            return Json(liste);
        }

        [HttpGet]
        public IActionResult GetRezervasyonDetay(int id)
        {
            var r = _context.Rezervasyonlar.Where(x=>x.IptalZamani==null)
                .Include(x => x.Musteri)
                .Include(x => x.Mekan)
                .Include(x => x.Paket)
                .Include(x => x.Odemeler)
                .Include(x => x.Personeller)
                .FirstOrDefault(x => x.Id == id);

            if (r == null) return Json(new { success = false });

            var bitis = r.BitisTarihi <= r.BaslangicTarihi ? r.BaslangicTarihi.AddHours(4) : r.BitisTarihi;

            return Json(new
            {
                success = true,
                data = new
                {
                    id = r.Id,
                    surum = KayitSurumu.Kod(r),
                    musteriId = r.MusteriId,
                    baslangic = r.BaslangicTarihi.ToString("yyyy-MM-ddTHH:mm"),
                    bitis = bitis.ToString("yyyy-MM-ddTHH:mm"),
                    tarihFormatli = r.BaslangicTarihi.ToString("dd MMMM yyyy dddd"),
                    saatFormatli = $"{r.BaslangicTarihi:HH:mm} - {bitis:HH:mm}",
                    islemTuru = r.SozlesmeDetayi,
                    vade = r.Vade?.ToString("yyyy-MM-dd"),
                    mekanId = r.MekanId,
                    mekanAd = r.Mekan != null ? r.Mekan.MekanAdi : "-",
                    paketId = r.PaketId,
                    paketSecimi = CekimPaketi.Oku(r)?.EkleriGetir(r.PaketId.GetValueOrDefault(), _context.Paketler.AsNoTracking().ToList()).Ekran(),
                    paketAd = r.Paket != null ? $"{CekimPaketi.Oku(r)?.Ad ?? r.Paket.PaketAdi} ({r.ToplamUcret:N2} ₺)" : "Standart / Özel Anlaşma",
                    toplamUcret = r.ToplamUcret,
                    alinanKapora = r.AlinanKapora,
                    kalanBakiye = r.ToplamUcret - r.AlinanKapora,
                    notlar = r.Notlar,
                    anaAd = r.Musteri?.AdSoyad,
                    telefon = r.Musteri?.Telefon,
                    email = r.Musteri?.Email, // GÜNCELLENDİ: Email artık detaya eksiksiz gönderiliyor
                    gelinAd = r.Musteri?.GelinAdSoyad,
                    damatAd = r.Musteri?.DamatAdSoyad,
                    gelinTC = r.Musteri?.GelinTC,
                    damatTC = r.Musteri?.DamatTC,
                    gelinTel = r.Musteri?.GelinTelefon,
                    damatTel = r.Musteri?.DamatTelefon,
                    gelinAdres = r.Musteri?.GelinAdres,
                    damatAdres = r.Musteri?.DamatAdres,
                    sozlesmeDosya = r.SozlesmeDosyaYolu,

                    odemeler = r.Odemeler.Select(o=>new {o.Tarih,o.Tutar,tur=o.IslemTuru,yontem=o.OdemeYontemi})
                        .Concat(_context.FinansHareketler.Where(f=>f.IadeRezId==id).ToList()
                            .Select(f=>new {f.Tarih,Tutar=-f.Tutar,tur="İade",yontem=f.Yontem??""}))
                        .OrderByDescending(o=>o.Tarih).Select(o=>new {tarih=o.Tarih.ToString("dd.MM.yyyy HH:mm"),tutar=o.Tutar,o.tur,o.yontem}).ToList(),
                    personeller = r.Personeller?.Select(p => new { id = p.Id, adSoyad = p.AdSoyad, gorev = p.Gorevi, ucret = p.GunlukUcret, telefon = p.Telefon }).ToList()
                }
            });
        }

        [HttpPost]
        public IActionResult TahsilatYap(int rezervasyonId, decimal tutar, string yontem, string aciklama)
        {
            var rez = _context.Rezervasyonlar.Find(rezervasyonId);
            if (decimal.Round(tutar,2)!=tutar || rez != null && tutar > rez.KalanBakiye) return Json(new { success = false, mesaj = "Tutar kalan bakiyeyi aşıyor." });
            if (rez != null && tutar > 0)
            {
                rez.AlinanKapora += tutar;
                _context.Odemeler.Add(new Odeme { RezervasyonId = rezervasyonId, Tutar = tutar, IslemTuru = string.IsNullOrEmpty(aciklama) ? "Ara Ödeme" : aciklama, OdemeYontemi = yontem, Tarih = DateTime.Now });
                _context.SaveChanges(); return Json(new { success = true });
            }
            return Json(new { success = false });
        }

        [HttpGet] public IActionResult GetMekanlar() { return Json(_context.Mekanlar.Select(m => new { id = m.Id, mekanAdi = m.MekanAdi }).ToList()); }
        [HttpGet] public IActionResult GetPaketler() { return Json(_context.Paketler.Select(p => new { id = p.Id, paketAdi = p.PaketAdi, fiyat = p.Fiyat, sureSaat = p.SureSaat }).ToList()); }

        // --- PERSONEL İŞLEMLERİ ---
        [HttpGet] public IActionResult GetPersoneller() { return Json(_context.Personeller.Select(p => new { id = p.Id, adSoyad = p.AdSoyad, gorev = p.Gorevi, ucret = p.GunlukUcret }).ToList()); }
        [HttpPost] public IActionResult PersonelEkle([FromBody] Personel per) { if (per != null && !string.IsNullOrWhiteSpace(per.AdSoyad) && !string.IsNullOrWhiteSpace(per.Gorevi) && per.GunlukUcret>=0) { _context.Personeller.Add(new Personel {AdSoyad=per.AdSoyad.Trim(),Gorevi=per.Gorevi.Trim(),Telefon=per.Telefon,GunlukUcret=per.GunlukUcret}); _context.SaveChanges(); return Json(new { success = true }); } return Json(new { success = false, mesaj = "Ad ve Görev alanları zorunludur!" }); }
        [HttpPost] public IActionResult PersonelAta(int rezervasyonId, int personelId) { using var tx = _context.Database.BeginTransaction(System.Data.IsolationLevel.Serializable); var rez = _context.Rezervasyonlar.Include(r => r.Personeller).FirstOrDefault(r => r.Id == rezervasyonId && r.IptalZamani==null); var per = _context.Personeller.Find(personelId); if (rez != null && per != null) { if (!rez.Personeller.Any(p => p.Id == personelId)) { if (_context.Rezervasyonlar.Any(x=>x.IptalZamani==null && x.Personeller.Any(p=>p.Id==personelId) && x.BaslangicTarihi < rez.BitisTarihi && x.BitisTarihi > rez.BaslangicTarihi)) return Json(new { success=false, mesaj="Personelin bu saatte çekimi var." }); rez.Personeller.Add(per); _context.SaveChanges(); tx.Commit(); return Json(new { success = true }); } return Json(new { success = false, mesaj = "Bu personel zaten atanmış!" }); } return Json(new { success = false, mesaj = "Kayıt bulunamadı!" }); }
        [HttpPost] public IActionResult PersonelCikar(int rezervasyonId, int personelId) { var rez = _context.Rezervasyonlar.Include(r => r.Personeller).FirstOrDefault(r => r.Id == rezervasyonId && r.IptalZamani==null); if (rez != null) { var per = rez.Personeller.FirstOrDefault(p => p.Id == personelId); if (per != null) { if (_context.FinansHareketler.Any(f => f.PersonelId == personelId)) return Json(new { success = false, mesaj = "Ödemeli görevi Personel ekranından yönetin." }); rez.Personeller.Remove(per); _context.SaveChanges(); return Json(new { success = true }); } } return Json(new { success = false }); }

        // --- SÖZLEŞME YAZDIR VE YÜKLE ---
        [HttpGet]
        public IActionResult SozlesmeYazdir(int id) => RedirectToAction("Index", "Sozlesme", new { rez = id });
        [HttpGet]
        public IActionResult MusteriBilgi(int id)
        {
            var m = _context.Musteriler.AsNoTracking().SingleOrDefault(x => x.Id == id);
            return m == null ? NotFound() : Json(new { m.AdSoyad, m.Telefon, m.Adres, m.Email, m.GelinAdSoyad, m.DamatAdSoyad, m.GelinTelefon, m.DamatTelefon, m.GelinAdres, m.DamatAdres, m.GelinTC, m.DamatTC });
        }
        [HttpGet]
        public IActionResult TeklifBilgi(int id)
        {
            var t = _context.Teklifler.Find(id);
            return t == null ? NotFound() : Json(new { t.MusteriAdSoyad, t.Telefon, t.Fiyat, t.Aciklama });
        }
    }
}