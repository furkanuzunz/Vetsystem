using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vetsystem.Models;
using Vetsystem.Services;
using Vetsystem.Security;

namespace Vetsystem.Controllers;

[Authorize(Policy = YetkiPolitikalari.KlinikIslemleri)]
public class HizmetlerController(IKlinikYonetimService yonetim) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(string? arama,
        CancellationToken cancellationToken) =>
        View(new HizmetListeViewModel(arama,
            await yonetim.KlinikGetirAsync(cancellationToken),
            await yonetim.HizmetleriListeleAsync(arama, cancellationToken)));

    [HttpGet]
    public async Task<IActionResult> Details([FromRoute] int id,
        CancellationToken cancellationToken)
    {
        var hizmet = await yonetim.HizmetGetirAsync(id, cancellationToken);
        return hizmet is null ? NotFound() : View(hizmet);
    }

    [Authorize(Roles = Roller.Admin)]
    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var klinik = await yonetim.KlinikGetirAsync(cancellationToken);
        return View(new HizmetFormViewModel
            { KlinikId = klinik?.Id ?? 0, KlinikAdi = klinik?.Ad });
    }

    [Authorize(Roles = Roller.Admin)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(HizmetFormViewModel input,
        CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            var sonuc = await yonetim.HizmetKaydetAsync(
                null, input, cancellationToken);
            if (sonuc.Basarili)
            {
                TempData["Basari"] = "Hizmet kaydedildi.";
                return RedirectToAction(nameof(Details),
                    new { id = sonuc.Id });
            }
            ModelState.HatalariEkle(sonuc);
        }
        await KlinikAdiniDoldur(input, cancellationToken);
        return View(input);
    }

    [Authorize(Roles = Roller.Admin)]
    [HttpGet]
    public async Task<IActionResult> Edit([FromRoute] int id,
        CancellationToken cancellationToken)
    {
        var hizmet = await yonetim.HizmetGetirAsync(id, cancellationToken);
        if (hizmet is null) return NotFound();
        return View(new HizmetFormViewModel
        {
            Ad = hizmet.Ad, Aciklama = hizmet.Aciklama,
            SureDakika = hizmet.SureDakika, Ucret = hizmet.Ucret,
            Aktif = hizmet.Aktif, KlinikId = hizmet.KlinikId,
            KlinikAdi = hizmet.Klinik.Ad
        });
    }

    [Authorize(Roles = Roller.Admin)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int id,
        HizmetFormViewModel input, CancellationToken cancellationToken)
    {
        if (await yonetim.HizmetGetirAsync(id, cancellationToken) is null)
            return NotFound();
        if (ModelState.IsValid)
        {
            var sonuc = await yonetim.HizmetKaydetAsync(id, input, cancellationToken);
            if (sonuc.Bulunamadi) return NotFound();
            if (sonuc.Basarili)
            {
                TempData["Basari"] = "Hizmet güncellendi.";
                return RedirectToAction(nameof(Details), new { id });
            }
            ModelState.HatalariEkle(sonuc);
        }
        await KlinikAdiniDoldur(input, cancellationToken);
        return View(input);
    }

    [Authorize(Roles = Roller.Admin)]
    [HttpGet]
    public async Task<IActionResult> Delete([FromRoute] int id,
        CancellationToken cancellationToken)
    {
        var hizmet = await yonetim.HizmetGetirAsync(id, cancellationToken);
        return hizmet is null ? NotFound() : View(hizmet);
    }

    [Authorize(Roles = Roller.Admin)]
    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed([FromRoute] int id,
        CancellationToken cancellationToken)
    {
        var sonuc = await yonetim.HizmetSilAsync(id, cancellationToken);
        if (sonuc.Bulunamadi) return NotFound();
        if (!sonuc.Basarili)
        {
            ModelState.HatalariEkle(sonuc);
            var hizmet = await yonetim.HizmetGetirAsync(id, cancellationToken);
            return hizmet is null ? NotFound() : View("Delete", hizmet);
        }
        TempData["Basari"] = "Hizmet silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task KlinikAdiniDoldur(HizmetFormViewModel input,
        CancellationToken cancellationToken) =>
        input.KlinikAdi = (await yonetim.KlinikGetirAsync(cancellationToken))?.Ad;
}
