using System;

namespace DugunTakipSistemi.Models
{
    public class Odeme
    {
        public string? Referans {get;set;}
        public int Id { get; set; }

        public int RezervasyonId { get; set; }
        public Rezervasyon Rezervasyon { get; set; } = null!;

        public decimal Tutar { get; set; }
        public DateTime Tarih { get; set; } = DateTime.Now;

        public string IslemTuru { get; set; } = string.Empty; // Örn: "Kapora", "Ara Ödeme", "Kalan Ödeme"
        public string OdemeYontemi { get; set; } = string.Empty; // Örn: "Nakit", "Kredi Kartı", "Havale"
        public string? Aciklama { get; set; }
    }
}