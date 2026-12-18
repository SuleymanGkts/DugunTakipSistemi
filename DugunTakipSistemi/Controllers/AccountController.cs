using DugunTakipSistemi.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
namespace DugunTakipSistemi.Controllers;

using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Security.Claims;
public record GuncelleModel(string MevcutSifre, string YeniKullaniciAdi, string YeniSifre);
public class AccountController(ApplicationDbContext db) : Controller
{
    readonly PasswordHasher<Hesap> hasher = new();
    [HttpGet, AllowAnonymous]
    public IActionResult Login()
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Home");
        return View();
    }
    private bool YerelDeneme()
    {
#if DEBUG
        return HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment()
            && string.IsNullOrWhiteSpace(HttpContext.RequestServices.GetRequiredService<IConfiguration>()["Studyo:Domain"])
            && HttpContext.Connection.RemoteIpAddress is { } ip && System.Net.IPAddress.IsLoopback(ip);
#else
        return false;
#endif
    }

    public static string Stamp(Hesap h) => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(h.Hash)));
    async Task Gir(Hesap h, bool remember = false)
    {
        var auth = CookieAuthenticationDefaults.AuthenticationScheme;
        var claims = new[] { new Claim(ClaimTypes.Name, h.Ad), new Claim(ClaimTypes.Role, h.Rol), new Claim("stamp", Stamp(h)) };
        await HttpContext.SignInAsync(auth, new ClaimsPrincipal(new ClaimsIdentity(claims, auth)), new AuthenticationProperties { IsPersistent = remember });
    }
    [AllowAnonymous, HttpPost, Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("login")]
    public async Task<IActionResult> Login(string kullaniciAdi, string sifre, bool beniHatirla)
    {
        if (DenemeOturumu.Giris(HttpContext,kullaniciAdi,sifre) is {} kod)
        {
            var auth = CookieAuthenticationDefaults.AuthenticationScheme;
            var kimlik = new ClaimsIdentity(new[] {
                new Claim(ClaimTypes.Name,"Yerel deneme"), new Claim(ClaimTypes.Role,"Admin"),
                new Claim(DenemeOturumu.Etiket,kod) },auth);
            await HttpContext.SignInAsync(auth,new ClaimsPrincipal(kimlik),new AuthenticationProperties { IsPersistent=false });
            db.Add(new Iz { Kullanici="Yerel deneme", Islem="Giriş", Kayit="Geçici oturum" });
            await db.SaveChangesAsync();
            return RedirectToAction("Index","Home");
        }
        if (sifre is { Length: < 12 } && !YerelDeneme())
        {
            ViewBag.Hata = "Bu ortamda en az 12 karakterli parola gerekir."; return View();
        }
        var h = db.Hesaplar.SingleOrDefault(x => x.Ad == kullaniciAdi && x.Aktif);
        if (h == null || string.IsNullOrEmpty(sifre) || hasher.VerifyHashedPassword(h, h.Hash, sifre) == PasswordVerificationResult.Failed)
        {
            ViewBag.Hata = "Kullanıcı adı veya parola hatalı."; return View();
        }
        await Gir(h, beniHatirla);
        db.Add(new Iz { Kullanici = h.Ad, Islem = "Giriş", Kayit = "Oturum" }); db.SaveChanges();
        return RedirectToAction("Index", "Home");
    }
    [HttpPost]
    public async Task<IActionResult> BilgiGuncelle([FromBody] GuncelleModel m)
    {
        if(User.HasClaim(c=>c.Type==DenemeOturumu.Etiket))
            return Json(new {success=false,mesaj="Hesabı değiştirmek için kendi hesabınızla giriş yapın."});
        var h = db.Hesaplar.Single(x => x.Ad == User.Identity!.Name);
        if (m == null || string.IsNullOrEmpty(m.MevcutSifre) || hasher.VerifyHashedPassword(h, h.Hash, m.MevcutSifre) == PasswordVerificationResult.Failed)
            return Json(new { success = false, mesaj = "Mevcut parola hatalı." });
        if (string.IsNullOrWhiteSpace(m.YeniKullaniciAdi) || string.IsNullOrWhiteSpace(m.YeniSifre) || m.YeniSifre.Trim().Length < 12 || db.Hesaplar.Any(x => x.Id != h.Id && x.Ad == m.YeniKullaniciAdi.Trim()))
            return Json(new { success = false, mesaj = "Benzersiz kullanıcı adı ve en az 12 karakterli parola girin." });
        h.Ad = m.YeniKullaniciAdi.Trim(); h.Hash = hasher.HashPassword(h, m.YeniSifre.Trim()); db.SaveChanges();
        await Gir(h); return Json(new { success = true, mesaj = "Hesap güncellendi." });
    }
    [HttpPost] public async Task<IActionResult> Logout() { await HttpContext.SignOutAsync(); return RedirectToAction("Login"); }
}
