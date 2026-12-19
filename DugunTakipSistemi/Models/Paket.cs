namespace DugunTakipSistemi.Models
{
    public class Paket
    {
        public int Id { get; set; }
        public string PaketAdi { get; set; } = string.Empty;
        public decimal Fiyat { get; set; }
        public string? IcerikJson { get; set; }
        public List<PaketKalemi> Kalemler() => string.IsNullOrEmpty(IcerikJson)
            ? [new("Paket bedeli", Fiyat)]
            : System.Text.Json.JsonSerializer.Deserialize<List<PaketKalemi>>(IcerikJson)!;
        public string Surum() => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
            System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(new {Id,PaketAdi,Fiyat,IcerikJson})));
        public int SureSaat { get; set; } // Takvimde kaç saat yer kaplayacağı
    }
    public record PaketKalemi(string Ad, decimal Fiyat);
}
