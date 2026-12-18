using System;

namespace DugunTakipSistemi.Models
{
    public class FinansHareket
    {
        public string? Kategori {get;set;}
        public string? Yontem {get;set;}
        public int? DosyaId {get;set;}
        public int? TedarikciId {get;set;}
        public int? IadeRezId { get;set; }
        public int? AlacakId {get;set;}
        public int? PersonelId {get;set;}
        public int Id { get; set; }
        public string Tur { get; set; } = string.Empty; // "Gider", "Ek Gelir", "Manuel Alacak"
        public decimal Tutar { get; set; }
        public string Aciklama { get; set; } = string.Empty;
        public DateTime Tarih { get; set; }

        // YENİ EKLENENLER: Bu işlem kiminle yapıldı?
        public string? MuhatapIsim { get; set; } // Dışarıdan manuel biri için
        public int? MusteriId { get; set; }      // Sistemdeki müşteri için
        public Musteri? Musteri { get; set; }
    }
}