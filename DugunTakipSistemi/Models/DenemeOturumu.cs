namespace DugunTakipSistemi.Models;
public static class DenemeOturumu
{
    public const string Etiket = "studyo-deneme";
#if DEBUG
    private static readonly string Anahtar = Guid.NewGuid().ToString("N");
    public static bool Acik(HttpContext ctx)
    {
        var cfg=ctx.RequestServices.GetRequiredService<IConfiguration>();
        return Environment.GetEnvironmentVariable("STUDYO_YEREL_DENEME")=="1"
            && ctx.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment()
            && string.IsNullOrWhiteSpace(cfg["Studyo:Domain"])
            && Yedek.Yerel(cfg.GetConnectionString("DefaultConnection"))
            && ctx.Request.IsHttps && ctx.Request.Host.Host.Equals("localhost",StringComparison.OrdinalIgnoreCase)
            && ctx.Connection.RemoteIpAddress is {} ip && System.Net.IPAddress.IsLoopback(ip)
            && !ctx.Request.Headers.ContainsKey("X-Forwarded-For") && !ctx.Request.Headers.ContainsKey("Forwarded")
            && !ctx.Request.Headers.ContainsKey("X-Forwarded-Proto");
    }
    public static string? Giris(HttpContext ctx,string ad,string sifre) =>
        ad=="admin" && sifre=="1234" && Acik(ctx) ? Anahtar : null;
    public static bool Dogrula(HttpContext ctx,string kod) => kod==Anahtar && Acik(ctx);
#else
    public static string? Giris(HttpContext ctx,string ad,string sifre) => null;
    public static bool Dogrula(HttpContext ctx,string kod) => false;
#endif
}
