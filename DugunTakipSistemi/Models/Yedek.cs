using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.AspNetCore.Identity;
namespace DugunTakipSistemi.Models;

public sealed class Yedek(IConfiguration cfg)
{
    readonly string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DugunTakipSistemi", "Backups");
    readonly SemaphoreSlim gate = new(1, 1);
    public static bool Yerel(string? s)
    {
        var c = new SqlConnectionStringBuilder(s);
        return c.DataSource.Equals(@"(localdb)\mssqllocaldb", StringComparison.OrdinalIgnoreCase) && c.InitialCatalog.Equals("DugunTakipDB", StringComparison.OrdinalIgnoreCase);
    }
    public List<FileInfo> Liste() => Directory.CreateDirectory(folder).GetFiles("DugunTakipDB-*.bak").OrderByDescending(x => x.LastWriteTime).ToList();
    async Task Run(string sql, string path)
    {
        var cs = cfg.GetConnectionString("DefaultConnection");
        if (!Yerel(cs)) throw new InvalidOperationException("Yalnızca yerel DugunTakipDB için.");
        var b = new SqlConnectionStringBuilder(cs) { InitialCatalog = "master", Pooling = false };
        await using var con = new SqlConnection(b.ConnectionString);
        await con.OpenAsync(); await using var cmd = con.CreateCommand();
        cmd.CommandText = sql; cmd.CommandTimeout = 180;
        cmd.Parameters.AddWithValue("@p", path); await cmd.ExecuteNonQueryAsync();
    }
    const string Verify = "RESTORE VERIFYONLY FROM DISK=@p WITH CHECKSUM";
    async Task Copy(bool yeni = true)
    {
        Directory.CreateDirectory(folder);
        var file = Path.Combine(folder, $"DugunTakipDB-{DateTime.Now:yyyyMMdd-HHmmss-fff}.bak");
        await Run("BACKUP DATABASE [DugunTakipDB] TO DISK=@p WITH COPY_ONLY, CHECKSUM; " + Verify, file);
        if (yeni) await File.WriteAllTextAsync(file + ".20261219202708_OrnekPaketKalemleri", "verified");
    }
    public async Task Al(bool daily = false)
    {
        await gate.WaitAsync();
        try { if (!daily || !Liste().Any(x => x.LastWriteTime.Date == DateTime.Today && x.Length > 0 && File.Exists(x.FullName + ".20261219202708_OrnekPaketKalemleri"))) await Copy(); await Harici.Dene(Liste()); }
        finally { gate.Release(); }
    }
    public async Task Disk(string? disk)
    {
        await gate.WaitAsync();
        try {Harici.Sec(disk);if(disk!=null){await Copy();await Harici.Dene(Liste());}}
        finally{gate.Release();}
    }
    public async Task Geri(string name)
    {
        await gate.WaitAsync();
        try
        {
            var file = Liste().Single(x => x.Name == name);
            await Run(Verify, file.FullName); await Copy();
            SqlConnection.ClearAllPools();
            await Run("""
        BEGIN TRY
        ALTER DATABASE [DugunTakipDB] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
        RESTORE DATABASE [DugunTakipDB] FROM DISK=@p WITH REPLACE, CHECKSUM;
        ALTER DATABASE [DugunTakipDB] SET MULTI_USER;
        END TRY
        BEGIN CATCH
        ALTER DATABASE [DugunTakipDB] SET MULTI_USER;
        THROW;
        END CATCH
        """, file.FullName);
        }
        finally { gate.Release(); }
    }
    public async Task Hazirla(ApplicationDbContext db, IWebHostEnvironment env, bool setup=false)
    {
        var cs = cfg.GetConnectionString("DefaultConnection");
        if (!Yerel(cs)) throw new InvalidOperationException("Yerel veritabanı ayarlarını kontrol edin.");
        var storage=db.GetService<IRelationalDatabaseCreator>();
        bool yerelBaslat = env.IsDevelopment() && string.IsNullOrWhiteSpace(cfg["Studyo:Domain"]);
        bool bos = !await storage.ExistsAsync() || !await storage.HasTablesAsync();
        if (bos && !setup && !yerelBaslat)
            throw new InvalidOperationException("Yeni veritabanı için önce --kur ile kurulumu çalıştırın.");

        var bilinen = db.Database.GetMigrations().ToArray();
        var uygulanan = bos ? Array.Empty<string>() : (await db.Database.GetAppliedMigrationsAsync()).ToArray();
        if (!bos && !Gecis.Sirali(bilinen, uygulanan))
            throw new InvalidOperationException("Veritabanı geçmişi eksik veya farklı bir sürüme ait. Otomatik güncelleme yapılmadı.");

        bool yedeklendi = false;
        if (uygulanan.Length < bilinen.Length)
        {
            Dictionary<string,long>? once = null;
            if (!bos)
            {
                await Copy(false);
                yedeklendi = true;
                once = await Gecis.Say(db);
                Console.WriteLine("Güncelleme öncesi yedek doğrulandı. " + folder);
            }
            await db.Database.MigrateAsync();
            if (once != null) Gecis.Kontrol(once, await Gecis.Say(db));
            Console.WriteLine("Veritabanı güncellendi.");
        }
        var hesapVar = await db.Hesaplar.AnyAsync();
        Hesap? yeni = null;
        if (!hesapVar)
        {
            if (!bos && !yedeklendi) await Copy(false);
#if DEBUG
            if (yerelBaslat && !setup)
            {
                yeni = new Hesap { Ad = "admin", Rol = "Admin", Aktif = true };
                yeni.Hash = new PasswordHasher<Hesap>().HashPassword(yeni, "1234");
                Console.WriteLine("Yerel deneme hesabı oluşturuldu. Yayından önce Hesabım üzerinden parolayı değiştirin.");
            }
            else
#endif
            {
                if ((!setup && !yerelBaslat) || Console.IsInputRedirected)
                    throw new InvalidOperationException("İlk yönetici için proje klasöründeki etkileşimli terminalde dotnet run -- --kur çalıştırın.");
                yeni = Gecis.Yonetici(env.ContentRootPath);
            }
        }
        await using (var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable))
        {
            if (!await db.Firmalar.AnyAsync()) db.Add(new Firma());
            if (yeni != null && !await db.Hesaplar.AnyAsync()) db.Add(yeni);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
        }
        if(setup && hesapVar) Console.WriteLine("Mevcut hesap ve kayıtlar korundu.");
        await Al(hesapVar);
    }
}
public class GunlukYedek(Yedek servis, IConfiguration config, ILogger<GunlukYedek> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        if (!Yedek.Yerel(config.GetConnectionString("DefaultConnection"))) return;
        using var timer = new PeriodicTimer(TimeSpan.FromHours(1));
        while (await timer.WaitForNextTickAsync(ct))
        {
            try { await servis.Al(true); } catch (Exception e) { log.LogError(e, "Günlük yedek alınamadı"); }
        }
    }
}
