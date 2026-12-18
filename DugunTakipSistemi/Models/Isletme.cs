using Microsoft.EntityFrameworkCore;
namespace DugunTakipSistemi.Models;

public class Firma
{
    public int Id { get; set; }
    public string Unvan { get; set; } = "Gökçe Prime";
    public string? Iletisim { get; set; }
    public string? Logo { get; set; }
    public string Metin { get; set; } = Ornek;
    public DateTime? Baslangic { get; set; }
    public DateTime? Bitis { get; set; }
    public int Kapasite { get; set; } = 1;
    public const string Ornek = """
ÖRNEK TASLAK • Firma onaylı metinle değiştiriniz.

1. Hizmet kapsamı
Çekimin yeri, saatleri ve seçilen hizmetler yukarıdaki rezervasyon bilgilerine göre planlanır. Paket kapsamı ve ek hizmetler taraflarca yazılı olarak netleştirilir.

2. Ödeme planı
Toplam bedel, yapılan ödemeler ve kalan tutar bu belgenin oluşturulduğu anı gösterir. Vade ve ödeme yöntemi aşağıdaki özel koşullarda belirtilir.

3. Değişiklikler
Tarih, çekim yeri ve hizmet kapsamındaki değişiklikler için tarafların yazılı onayı alınır.

4. İptal, erteleme ve iade
Uygulanacak koşullar ve mücbir sebep halinde izlenecek yol imzadan önce taraflarca doldurulur.

Özel koşullar, vergi durumu ve ödeme tarihleri: …………………………
""";
}
public class Belge
{
    public int Id { get; set; }
    public int RezId { get; set; }
    public int Surum { get; set; }
    public DateTime Tarih { get; set; } = DateTime.Now;
    public string Ad { get; set; } = "";
    public string Firma { get; set; } = "";
    public string? Logo { get; set; }
    public string Bilgi { get; set; } = "";
    public string Metin { get; set; } = "";
    public string Durum { get; set; } = "Taslak";
    public int? DosyaId { get; set; }
    public string No => $"SZ-{Tarih.Year}-{Id:D5}";
}
public class Evrak
{
    public int Id { get; set; }
    public string Tip { get; set; } = "";
    public byte[] Veri { get; set; } = [];
}
public class Hesap
{
    public int Id { get; set; }
    public string Ad { get; set; } = "";
    public string Hash { get; set; } = "";
    public string Rol { get; set; } = "Okuyucu";
    public bool Aktif { get; set; } = true;
}
public class Iz
{
    public int Id { get; set; }
    public DateTime Zaman { get; set; } = DateTime.Now;
    public string Kullanici { get; set; } = "";
    public string Islem { get; set; } = "";
    public string Kayit { get; set; } = "";
}
public partial class ApplicationDbContext
{
    public DbSet<Firma> Firmalar => Set<Firma>();
    public DbSet<Belge> Belgeler => Set<Belge>();
    public DbSet<Evrak> Evraklar => Set<Evrak>();
    public DbSet<Hesap> Hesaplar => Set<Hesap>();
    public DbSet<Iz> Izler => Set<Iz>();
    public string Kullanici { get; set; } = "Sistem";
    private static void Configure(ModelBuilder m)
    {
        m.Entity<Belge>().HasIndex(x => new { x.RezId, x.Surum }).IsUnique();
        m.Entity<Hesap>().HasIndex(x => x.Ad).IsUnique();
        m.Entity<Rezervasyon>().HasIndex(x => x.TeklifId).IsUnique();
        m.Entity<Rezervasyon>().Property(x => x.AlinanKapora).IsConcurrencyToken();
        m.Entity<Tedarikci>().Property(x => x.Bakiye).IsConcurrencyToken();
        m.Entity<FinansHareket>().Property(x => x.Tutar).IsConcurrencyToken();
        m.Entity<Belge>().Property(x => x.Durum).IsConcurrencyToken();
        m.Entity<Rezervasyon>().HasQueryFilter(x=>!EF.Property<bool>(x.Musteri, "Silindi"));
        Archive<Musteri>(m); Archive<Odeme>(m); Archive<FinansHareket>(m); Archive<Paket>(m); Archive<Teklif>(m); Archive<Tedarikci>(m); Archive<GenelNot>(m);
    }
    static void Archive<T>(ModelBuilder m) where T : class
    {
        m.Entity<T>().Property<bool>("Silindi").IsConcurrencyToken();
        m.Entity<T>().HasQueryFilter(x => !EF.Property<bool>(x, "Silindi"));
    }
    void Track()
    {
        foreach (var e in ChangeTracker.Entries().Where(e => e.Entity is not Iz && e.State is EntityState.Added or EntityState.Deleted or EntityState.Modified).ToList())
        {
            var op = e.State switch { EntityState.Added => "Eklendi", EntityState.Deleted => "Silindi", _ => "Güncellendi" };
            if (e.State == EntityState.Deleted && e.Metadata.FindProperty("Silindi") != null)
            {
                e.State = EntityState.Unchanged;
                e.Property("Silindi").CurrentValue = true;
            }
            else if (e.State == EntityState.Modified && e.Metadata.FindProperty("Silindi") != null && e.Property("Silindi").IsModified) op = "Geri alındı";
            Izler.Add(new Iz { Kullanici = Kullanici, Islem = op, Kayit = e.Metadata.ClrType.Name + (e.State == EntityState.Added ? "" : " #" + string.Join("-", e.Metadata.FindPrimaryKey()!.Properties.Select(p => e.Property(p.Name).CurrentValue))) });
        }
    }
    public override int SaveChanges(bool acceptAllChangesOnSuccess) { Track(); return base.SaveChanges(acceptAllChangesOnSuccess); }
    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken ct = default) { Track(); return base.SaveChangesAsync(acceptAllChangesOnSuccess, ct); }
}
