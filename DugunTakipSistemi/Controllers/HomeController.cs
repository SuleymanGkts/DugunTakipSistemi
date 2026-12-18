using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DugunTakipSistemi.Models; // Kendi namespace'ine g�re buras� de�i�ebilir
using Microsoft.AspNetCore.Authorization;
[Authorize]
public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;
    private readonly ApplicationDbContext _context; // 1. DbContext'i tan�ml�yoruz

    // 2. Constructor (Yap�c� metot) ile dependency injection yap�yoruz
    public HomeController(ILogger<HomeController> logger, ApplicationDbContext context)
    {
        _logger = logger;
        _context = context;
    }

    public IActionResult Index()
    {
        var bugun = DateTime.Today;
        var dun = bugun.AddDays(-1);
        var yarin = bugun.AddDays(1);

        var plan = _context.Rezervasyonlar.AsNoTracking().Where(x=>x.IptalZamani==null);
        ViewBag.Hafta=plan.Count(x=>x.BaslangicTarihi>=DateTime.Now && x.BaslangicTarihi<bugun.AddDays(8));
        ViewBag.Geciken=plan.Count(x=>(x.ToplamUcret>x.AlinanKapora && (x.Vade??x.BaslangicTarihi)<bugun)
            || (x.FotografTeslim==null && x.FotografVade<bugun) || (x.AlbumTeslim==null && x.AlbumVade<bugun));
        var aktifIsler = plan
            .Include(r => r.Mekan)
            .Include(r => r.Musteri)
            .Where(r => r.BaslangicTarihi.Date >= dun && r.BaslangicTarihi.Date <= yarin)
            .OrderBy(r => r.BaslangicTarihi)
            .ToList();

        ViewBag.AktifIsler = aktifIsler;

        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }
}