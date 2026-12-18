using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vetsystem.Models;
using Vetsystem.Models.InputModels;
using Vetsystem.Services;
using Vetsystem.Security;

namespace Vetsystem.Controllers;

[Authorize(Policy = YetkiPolitikalari.UyeKayitlari)]
public class HayvanSahipleriController(IKlinikKayitService kayitlar)
    : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(
        string? arama, CancellationToken cancellationToken)
    {
        if (User.IsInRole(Roller.Admin))
            return View(new HayvanSahibiListeViewModel(arama,
                await kayitlar.SahipleriListeleAsync(arama, cancellationToken)));

        // Üyenin kişisel sayfasını arama parametresi gizleyemez.
        // Her iki okuma da kullanıcı sahipliğini denetleyen mevcut servisten gelir.
        var kayitlarim = await kayitlar.SahipleriListeleAsync(null, cancellationToken);
        var satir = kayitlarim.SingleOrDefault();
        var profil = satir is null ? null
            : await kayitlar.SahipGetirAsync(satir.Id, cancellationToken);
        return View(new HayvanSahibiListeViewModel(null, kayitlarim)
        { UyeProfili = profil });
    }

    [HttpGet]
    public async Task<IActionResult> Details(
        [FromRoute] int id, CancellationToken cancellationToken)
    {
        var sahip = await kayitlar.SahipGetirAsync(id, cancellationToken);
        return sahip is null ? NotFound() : View(sahip);
    }

    [HttpGet]
    public IActionResult Create() => View(new HayvanSahibiInputModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        HayvanSahibiInputModel input, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return View(input);
        var sonuc = await kayitlar.SahipKaydetAsync(
            null, input, cancellationToken);
        if (sonuc.Bulunamadi) return NotFound();
        if (!sonuc.Basarili)
        {
            ModelState.HatalariEkle(sonuc);
            return View(input);
        }

        TempData["Basari"] = "Hayvan sahibi kaydedildi.";
        return RedirectToAction(nameof(Details), new { id = sonuc.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(
        [FromRoute] int id, CancellationToken cancellationToken)
    {
        var sahip = await kayitlar.SahipGetirAsync(id, cancellationToken);
        if (sahip is null) return NotFound();
        return View(new HayvanSahibiInputModel
        {
            Ad = sahip.Ad, Soyad = sahip.Soyad,
            Telefon = sahip.Telefon, Eposta = sahip.Eposta
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        [FromRoute] int id, HayvanSahibiInputModel input,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            if (await kayitlar.SahipGetirAsync(id, cancellationToken) is null)
                return NotFound();
            return View(input);
        }

        var sonuc = await kayitlar.SahipKaydetAsync(
            id, input, cancellationToken);
        if (sonuc.Bulunamadi) return NotFound();
        if (!sonuc.Basarili)
        {
            ModelState.HatalariEkle(sonuc);
            return View(input);
        }

        TempData["Basari"] = "Hayvan sahibi bilgileri güncellendi.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Delete(
        [FromRoute] int id, CancellationToken cancellationToken)
    {
        var sahip = await kayitlar.SahipGetirAsync(id, cancellationToken);
        return sahip is null ? NotFound() : View(sahip);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(
        [FromRoute] int id, CancellationToken cancellationToken)
    {
        var sonuc = await kayitlar.SahipSilAsync(id, cancellationToken);
        if (sonuc.Bulunamadi) return NotFound();
        if (!sonuc.Basarili)
        {
            ModelState.HatalariEkle(sonuc);
            var sahip = await kayitlar.SahipGetirAsync(id, cancellationToken);
            return sahip is null ? NotFound() : View("Delete", sahip);
        }

        TempData["Basari"] = "Hayvan sahibi silindi.";
        return RedirectToAction(nameof(Index));
    }
}
