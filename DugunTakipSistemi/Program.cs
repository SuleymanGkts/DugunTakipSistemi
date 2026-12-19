using Microsoft.EntityFrameworkCore;
using DugunTakipSistemi.Models;
using DugunTakipSistemi.Controllers;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Mvc;
using System.Globalization;
using System.Threading.RateLimiting;

var setup = args.Contains("--kur");
var builder = WebApplication.CreateBuilder(args.Where(x=>x!="--kur").ToArray());
var domain=builder.Configuration["Studyo:Domain"]?.Trim();
var server=!string.IsNullOrEmpty(domain);
if(server && (!domain!.Contains('.') || Uri.CheckHostName(domain)!=UriHostNameType.Dns || builder.Environment.IsDevelopment()))
    throw new InvalidOperationException("Sunucu için geçerli bir alan adı ve Production ortamı gerekli.");
if(server)
{
    builder.Services.AddAntiforgery(o=>o.Cookie.SecurePolicy=CookieSecurePolicy.Always);
    builder.Services.Configure<Microsoft.AspNetCore.Mvc.CookieTempDataProviderOptions>(o=>o.Cookie.SecurePolicy=CookieSecurePolicy.Always);
}
if (!builder.Environment.IsDevelopment())
    builder.WebHost.ConfigureKestrel(options=>options.Listen(System.Net.IPAddress.Loopback,5187));
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Services.AddControllersWithViews(o => { o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()); o.ModelBinderProviders.Insert(0, new ParaProvider()); });
builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddSingleton<Yedek>();
builder.Services.AddSingleton<SmsAyar>();
builder.Services.AddHttpClient<Netgsm>(c=>c.Timeout=TimeSpan.FromSeconds(15))
    .ConfigurePrimaryHttpMessageHandler(()=>new HttpClientHandler{AllowAutoRedirect=false});
builder.Services.AddHostedService<GunlukYedek>();
builder.Services.AddAuthorization(o => o.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(o =>
{
    o.LoginPath = "/Account/Login";
    o.ExpireTimeSpan = TimeSpan.FromHours(10);
    o.Cookie.Name = "Cekim.Oturum";
#if DEBUG
    if (builder.Environment.IsDevelopment() && !server) o.Cookie.Name = "Cekim.YerelDeneme";
#endif
    o.Cookie.HttpOnly = true;
    if(server) o.Cookie.SecurePolicy=CookieSecurePolicy.Always;
    o.Cookie.SameSite = SameSiteMode.Strict;
    o.Events.OnValidatePrincipal = async ctx =>
    {
        var db = ctx.HttpContext.RequestServices.GetRequiredService<ApplicationDbContext>();
        var user = ctx.Principal!;
        if(user.FindFirst(DenemeOturumu.Etiket) is {} deneme)
        {
            if(!DenemeOturumu.Dogrula(ctx.HttpContext,deneme.Value)) ctx.RejectPrincipal();
            return;
        }
        var h = await db.Hesaplar.AsNoTracking().SingleOrDefaultAsync(x => x.Ad == user.Identity!.Name && x.Aktif);
        if (h == null || !user.IsInRole(h.Rol) || user.FindFirst("stamp")?.Value != AccountController.Stamp(h)) ctx.RejectPrincipal();
    };
    o.Events.OnRedirectToAccessDenied = ctx => { ctx.Response.StatusCode = 403; return ctx.Response.WriteAsync("Bu işlem için yönetici yetkisi gerekli."); };
});
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = 429;
    o.AddFixedWindowLimiter("login", opt => { opt.Window = TimeSpan.FromMinutes(1); opt.PermitLimit = 12; });
});
var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var sp = scope.ServiceProvider;

    await sp.GetRequiredService<Yedek>().Hazirla(sp.GetRequiredService<ApplicationDbContext>(), app.Environment, setup);
}
if (setup) { Console.WriteLine("Veritabanı hazır. Yedek kontrolü tamamlandı."); return; }
var tr = CultureInfo.GetCultureInfo("tr-TR");
CultureInfo.DefaultThreadCurrentCulture = tr;
CultureInfo.DefaultThreadCurrentUICulture = tr;
if (app.Environment.IsDevelopment()) app.UseHttpsRedirection();
else
{
    app.UseExceptionHandler(handler => handler.Run(async ctx =>
    {
        ctx.Response.StatusCode = 500;
        await ctx.Response.WriteAsync("İşlem tamamlanamadı. Lütfen kayıtları kontrol edin.");
    }));
    if(!server) app.Lifetime.ApplicationStarted.Register(() => {
        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("http://127.0.0.1:5187/"){ UseShellExecute=true }); }
        catch { Console.WriteLine("http://127.0.0.1:5187/"); }
    });
}
app.Use(async (ctx, next) =>
{
    if (ctx.Connection.RemoteIpAddress is not { } ip || !System.Net.IPAddress.IsLoopback(ip))
    {
        ctx.Response.StatusCode=403; return;
    }
    // Only the reverse proxy on this machine can reach the production listener.
    if(server)
    {
        if(!string.Equals(ctx.Request.Host.Host,domain,StringComparison.OrdinalIgnoreCase)
           || ctx.Request.Headers["X-Forwarded-Proto"].ToString()!="https")
        { ctx.Response.StatusCode=403; return; }
        ctx.Request.Scheme="https";
        ctx.Response.Headers["Strict-Transport-Security"]="max-age=31536000";

    }
    ctx.Response.Headers["Cache-Control"]="private, no-store";
    ctx.Response.Headers["Referrer-Policy"]="no-referrer";
    ctx.Response.Headers["Content-Security-Policy"]="default-src 'self'; img-src 'self' data: blob:; style-src 'self' 'unsafe-inline'; font-src 'self' data:; object-src 'none'; frame-ancestors 'none'; base-uri 'self'; form-action 'self'";
    ctx.Response.Headers["X-Content-Type-Options"] = "nosniff";
    ctx.Response.Headers["X-Frame-Options"] = "SAMEORIGIN";
    await next();
});
app.MapGet("/studyo.webmanifest",()=>Results.File(Path.Combine(app.Environment.WebRootPath,"studyo.webmanifest"),"application/manifest+json")).AllowAnonymous();
app.UseWhen(c => !c.Request.Path.StartsWithSegments("/uploads"), b => b.UseStaticFiles());
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.Use(async (ctx, next) =>
{
    var db = ctx.RequestServices.GetRequiredService<ApplicationDbContext>();
    db.Kullanici = ctx.User.Identity?.Name ?? "Ziyaretçi";
    ctx.Response.Headers.CacheControl = "private, no-store";
    if (ctx.User.Identity?.IsAuthenticated == true && !ctx.Request.Path.StartsWithSegments("/Account"))
    {
        var expired = !Lisans.Aktif;
        var action = ctx.GetEndpoint()?.Metadata.GetMetadata<Microsoft.AspNetCore.Mvc.Controllers.ControllerActionDescriptor>();
        var izin = action?.ControllerName=="Yonetim" && action.ActionName is "Etkinlestir" or "Yedekle";
        if (!HttpMethods.IsGet(ctx.Request.Method) && !HttpMethods.IsHead(ctx.Request.Method) &&
           (ctx.User.IsInRole("Okuyucu") || expired && !izin))
        {
            ctx.Response.StatusCode = 403; await ctx.Response.WriteAsync("Salt okunur erişim."); return;
        }
    }
    ctx.Items["CanliKod"]=CanliKayit.Kod;
    var degisti=false;
    if(ctx.User.Identity?.IsAuthenticated==true && !HttpMethods.IsGet(ctx.Request.Method))
        db.SavedChanges+=(_,e)=>degisti |= e.EntitiesSavedCount>0;
    try { await next(); }
    catch (DbUpdateConcurrencyException) when (!ctx.Response.HasStarted)
    {
        ctx.Response.StatusCode = 409; await ctx.Response.WriteAsJsonAsync(new { success = false, mesaj = "Kayıt değişti. Sayfayı yenileyin." });
    }
    finally
    {
        // Controllers close their transactions before the notification is released.
        if(degisti && ctx.Response.StatusCode<400) CanliKayit.Bildir();
    }
});
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = c =>
    {
        if (c.Context.Request.Path.StartsWithSegments("/uploads")) c.Context.Response.Headers.ContentDisposition = "attachment";
    }
});
app.MapGet("/canli/kayit",async (string? kod,CancellationToken ct) =>
{
    var yeniKod = await CanliKayit.Bekle(kod,ct);
    if (ct.IsCancellationRequested) return Results.Empty;
    return Results.Json(new {kod=yeniKod});
}).RequireAuthorization();
app.MapControllerRoute("login", "", new { controller = "Account", action = "Login" });
app.MapGet("/Rezervasyon/TeklifBilgi/{id?}", () => Results.NotFound());
app.MapControllerRoute("default", "{controller}/{action=Index}/{id?}");
app.Run();

