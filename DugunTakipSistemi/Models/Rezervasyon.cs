using System.ComponentModel.DataAnnotations;

namespace DugunTakipSistemi.Models
{
    public class Rezervasyon
    {
        public DateTime? IptalZamani {get;set;}
        public string? IptalNedeni {get;set;}
        public string? Asama {get;set;}
        public DateTime? FotografVade {get;set;}
        public DateTime? AlbumVade {get;set;}
        public DateTime? FotografTeslim {get;set;}
        public DateTime? AlbumTeslim {get;set;}
        public int? TeklifId {get;set;}
        public DateTime? Vade {get;set;}
        public int Id { get; set; }

        // Müşteri Bağlantısı
        public int MusteriId { get; set; }
        public Musteri Musteri { get; set; } = null!;

        // Paket/Hizmet Bağlantısı
        public string? PaketSecimiJson { get; set; }
        public int? PaketId { get; set; }
        public Paket? Paket { get; set; }

        public DateTime BaslangicTarihi { get; set; } // Takvim başlangıç
        public DateTime BitisTarihi { get; set; }   // Takvim bitiş

        public decimal ToplamUcret { get; set; }
        public decimal AlinanKapora { get; set; }
        public decimal KalanBakiye => IptalZamani.HasValue ? 0 : ToplamUcret - AlinanKapora;

        public string? SozlesmeDetayi { get; set; }
        public int MekanId { get; set; }
        public Mekan? Mekan { get; set; }
        [DataType(DataType.MultilineText)]
        public string? Notlar { get; set; }
        // ... (Senin mevcut kodların)
        [DataType(DataType.MultilineText)]

        public int? KisiSayisi { get; set; }



        public string? SozlesmeDosyaYolu { get; set; }

        // Bu rezervasyona yapılan tüm ödemelerin geçmişi
        public ICollection<Odeme> Odemeler { get; set; } = new List<Odeme>();

       
        public ICollection<Personel> Personeller { get; set; } = new List<Personel>();

    }
}