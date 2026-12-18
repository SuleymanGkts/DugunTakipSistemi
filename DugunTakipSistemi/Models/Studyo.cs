using Microsoft.EntityFrameworkCore;
namespace DugunTakipSistemi.Models;

public class Sayim
{
    public int Id {get;set;}
    public DateTime Zaman {get;set;}=DateTime.Now;
    public bool Acilis {get;set;}
    public decimal Beklenen {get;set;}
    public decimal Tutar {get;set;}
    public string? Not {get;set;}
    public string Kullanici {get;set;}="";
}
public class MesajKaydi
{
    public int Id {get;set;}
    public Guid Anahtar {get;set;}
    public int MusteriId {get;set;}
    public DateTime Zaman {get;set;}=DateTime.Now;
    public string Durum {get;set;}="";
    public string? Gorev {get;set;}
}
public partial class ApplicationDbContext
{
    public DbSet<Sayim> Sayimlar=>Set<Sayim>();
    public DbSet<MesajKaydi> Mesajlar=>Set<MesajKaydi>();
    static void Studyo(ModelBuilder m)
    {
        m.Entity<Sayim>().Property(x=>x.Tutar).HasPrecision(18,2);
        m.Entity<Sayim>().Property(x=>x.Beklenen).HasPrecision(18,2);
        m.Entity<Sayim>().HasIndex(x=>x.Acilis).IsUnique().HasFilter("[Acilis] = 1");
        m.Entity<MesajKaydi>().HasIndex(x=>x.Anahtar).IsUnique();
        m.Entity<FinansHareket>().HasOne<Rezervasyon>().WithMany().HasForeignKey(x=>x.IadeRezId).OnDelete(DeleteBehavior.Restrict);
        m.Entity<Rezervasyon>().Property(x=>x.IptalZamani).IsConcurrencyToken();
        m.Entity<Rezervasyon>().Property(x=>x.FotografVade).IsConcurrencyToken();
        m.Entity<Rezervasyon>().Property(x=>x.AlbumVade).IsConcurrencyToken();
        m.Entity<Rezervasyon>().Property(x=>x.FotografTeslim).IsConcurrencyToken();
        m.Entity<Rezervasyon>().Property(x=>x.AlbumTeslim).IsConcurrencyToken();
        m.Entity<Rezervasyon>().Property(x=>x.BaslangicTarihi).IsConcurrencyToken();
        m.Entity<Rezervasyon>().Property(x=>x.BitisTarihi).IsConcurrencyToken();
        m.Entity<Rezervasyon>().Property(x=>x.Asama).IsConcurrencyToken();
    }
}
