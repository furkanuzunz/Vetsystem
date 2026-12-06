using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Vetsystem.Models;

namespace Vetsystem.Controllers;

[Microsoft.AspNetCore.Authorization.AllowAnonymous]
public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;

    public HomeController(ILogger<HomeController> logger)
    {
        _logger = logger;
    }

    public IActionResult Index()
    {
        var model = new AnaSayfaViewModel
        {
            Baslik = "Vetsystem",
            Aciklama = "Veteriner Kliniği Randevu ve Hasta Takip Sistemi",
            TanitimAlanlari = new List<TanitimAlaniViewModel>
            {
                new()
                {
                    Kimlik = "hizmetler", Sira = "01", Baslik = "Hizmetler",
                    Aciklama = "Klinik ve hizmet kayıtları yerel geliştirme ekranlarında yönetilebiliyor. Muayene geçmişi henüz geliştirilmedi."
                },
                new()
                {
                    Kimlik = "veterinerler", Sira = "02", Baslik = "Veterinerler",
                    Aciklama = "Klinik ekibini ve veterinerlerin çalışma bilgilerini görüntüleyebileceğiniz bir alan planlanıyor."
                },
                new()
                {
                    Kimlik = "randevular", Sira = "03", Baslik = "Randevular",
                    Aciklama = "Randevu oluşturma ve günlük takvimi izleme özellikleri planlanıyor. Bu sürümde randevu alınmıyor."
                }
            }
        };

        _logger.LogInformation("Vetsystem ana sayfası görüntülendi.");
        return View(model);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
