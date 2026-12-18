using System.Collections.Generic;

namespace DugunTakipSistemi.Models
{
    public class Personel
    {
        public int Id { get; set; }
        public string AdSoyad { get; set; } = string.Empty;
        public string? Telefon { get; set; }
        public string Gorevi { get; set; } = string.Empty;

        // YENİ EKLENEN SÜTUN: Personelin aldığı ücret/yevmiye
        public decimal GunlukUcret { get; set; }

        public ICollection<Rezervasyon> Rezervasyonlar { get; set; } = new List<Rezervasyon>();
    }
}