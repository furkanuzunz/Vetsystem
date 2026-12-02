using Microsoft.AspNetCore.Mvc;
using Vetsystem.Filters;
using Vetsystem.Models;
using Vetsystem.Models.InputModels;
using Vetsystem.Services;

namespace Vetsystem.Controllers;

[DevelopmentOnly]
public class KlinikYonetimiController(IKlinikYonetimService yonetim) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        View(await yonetim.KlinikGetirAsync(cancellationToken));

    [HttpGet]
    public async Task<IActionResult> Edit(CancellationToken cancellationToken)
    {
        var klinik = await yonetim.KlinikGetirAsync(cancellationToken);
        return View(klinik is null ? new KlinikInputModel() : new KlinikInputModel
        {
            Ad = klinik.Ad, Telefon = klinik.Telefon, Eposta = klinik.Eposta,
            Adres = klinik.Adres, Aciklama = klinik.Aciklama
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(KlinikInputModel input,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return View(input);
        var sonuc = await yonetim.KlinikKaydetAsync(input, cancellationToken);
        if (!sonuc.Basarili)
        {
            ModelState.HatalariEkle(sonuc);
            return View(input);
        }
        TempData["Basari"] = "Klinik bilgileri kaydedildi. Çalışma saatlerini kontrol edin.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> CalismaSaatleri([FromRoute] int id,
        CancellationToken cancellationToken)
    {
        var klinik = await yonetim.KlinikGetirAsync(cancellationToken);
        if (klinik is null || klinik.Id != id) return NotFound();
        var model = new HaftalikCalismaInputModel
        {
            Gunler = HaftaGunleri.Sira.Select(gun =>
            {
                var saat = klinik.CalismaSaatleri.SingleOrDefault(s => s.Gun == gun);
                return new CalismaGunuInputModel
                {
                    Gun = gun, Kapali = saat?.Kapali ?? true,
                    AcilisSaati = saat?.AcilisSaati, KapanisSaati = saat?.KapanisSaati
                };
            }).ToList()
        };
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CalismaSaatleri([FromRoute] int id,
        HaftalikCalismaInputModel input, CancellationToken cancellationToken)
    {
        var klinik = await yonetim.KlinikGetirAsync(cancellationToken);
        if (klinik is null || klinik.Id != id) return NotFound();
        if (!ModelState.IsValid) return View(input);
        var sonuc = await yonetim.SaatleriKaydetAsync(id, input, cancellationToken);
        if (sonuc.Bulunamadi) return NotFound();
        if (!sonuc.Basarili)
        {
            ModelState.HatalariEkle(sonuc);
            return View(input);
        }
        TempData["Basari"] = "Haftalık çalışma saatleri kaydedildi.";
        return RedirectToAction(nameof(Index));
    }
}
