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
        if (yeni) await File.WriteAllTextAsync(file + ".20261215175137_StudyoAkisi", "verified");
    }
    public async Task Al(bool daily = false)
    {
        await gate.WaitAsync();
        try { if (!daily || !Liste().Any(x => x.LastWriteTime.Date == DateTime.Today && x.Length > 0 && File.Exists(x.FullName + ".20261215175137_StudyoAkisi"))) await Copy(); await Harici.Dene(Liste()); }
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
        if (!await storage.ExistsAsync() || !await storage.HasTablesAsync())
        {
            if (!setup) throw new InvalidOperationException("Önce Kur.cmd ile ilk kurulumu yapın.");
            await db.Database.MigrateAsync();
        }
        var pending = (await db.Database.GetPendingMigrationsAsync()).ToArray();
        if (pending.Length > 0)
        {
            if (pending.Any(x => x is not ("20261215175137_StudyoAkisi" or "20261215154906_IsletmePaneli"))) throw new InvalidOperationException("Önce temel şema güncellemelerini doğrulayın.");
            var n = db.Musteriler.IgnoreQueryFilters().Count();
            var r = db.Rezervasyonlar.Count();
            await Copy(false); await db.Database.MigrateAsync();
            if (db.Musteriler.IgnoreQueryFilters().Count() != n || db.Rezervasyonlar.Count() != r) throw new InvalidOperationException("Kayıt sayısı değişti.");
        }
        if (!db.Firmalar.Any()) db.Add(new Firma());
        if (setup && db.Hesaplar.Any()) Console.WriteLine("Mevcut hesap ve kayıtlar korundu.");
        if (!db.Hesaplar.Any())
        {
            if (!setup || Console.IsInputRedirected || db.Musteriler.IgnoreQueryFilters().Any() || db.Izler.Any())
                throw new InvalidOperationException("Yönetici hesabı yok. Boş veritabanı için Kur.cmd kullanın.");
            Console.Write("Yönetici adı: ");
            var name=Console.ReadLine()?.Trim();
            string Password()
            {
                var value = new System.Text.StringBuilder();
                while(true)
                {
                    var k=Console.ReadKey(true);
                    if(k.Key==ConsoleKey.Enter){Console.WriteLine(); return value.ToString();}
                    if(k.Key==ConsoleKey.Backspace && value.Length>0)value.Length--;
                    else if(!char.IsControl(k.KeyChar))value.Append(k.KeyChar);
                }
            }
            Console.Write("Şifre (en az 12 karakter, yazarken görünmez): ");
            var pw=Password();
            Console.Write("Şifre tekrar: ");
            if(Password()!=pw || pw.Trim().Length<12 || string.IsNullOrWhiteSpace(name))
                throw new InvalidOperationException("Bilgiler doğrulanamadı. Kurulumu tekrar başlatın.");
            var h=new Hesap{Ad=name,Rol="Admin",Aktif=true};
            h.Hash=new PasswordHasher<Hesap>().HashPassword(h,pw);
            db.Add(h);
        }
        await db.SaveChangesAsync();
        await Al(true);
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
