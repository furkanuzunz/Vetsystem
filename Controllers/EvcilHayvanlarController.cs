using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Vetsystem.Models;
using Vetsystem.Services;
using Vetsystem.Security;

namespace Vetsystem.Controllers;

[Authorize(Policy = YetkiPolitikalari.UyeKayitlari)]
public class EvcilHayvanlarController(IKlinikKayitService kayitlar)
    : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(
        string? arama, CancellationToken cancellationToken) =>
        View(new EvcilHayvanListeViewModel(arama,
            await kayitlar.HayvanlariListeleAsync(arama, cancellationToken)));

    [HttpGet]
    public async Task<IActionResult> Details(
        [FromRoute] int id, CancellationToken cancellationToken)
    {
        var hayvan = await kayitlar.HayvanGetirAsync(id, cancellationToken);
        return hayvan is null ? NotFound() : View(hayvan);
    }

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var input = new EvcilHayvanFormViewModel();
        await SahipleriDoldurAsync(input, cancellationToken);
        return View(input);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        EvcilHayvanFormViewModel input, CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            var sonuc = await kayitlar.HayvanKaydetAsync(
                null, input, cancellationToken);
            if (sonuc.Bulunamadi) return NotFound();
            if (sonuc.Basarili)
            {
                TempData["Basari"] = "Evcil hayvan kaydedildi.";
                return RedirectToAction(nameof(Details), new { id = sonuc.Id });
            }
            ModelState.HatalariEkle(sonuc);
        }

        await SahipleriDoldurAsync(input, cancellationToken);
        return View(input);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(
        [FromRoute] int id, CancellationToken cancellationToken)
    {
        var hayvan = await kayitlar.HayvanGetirAsync(id, cancellationToken);
        if (hayvan is null) return NotFound();
        var input = new EvcilHayvanFormViewModel
        {
            Ad = hayvan.Ad, Tur = hayvan.Tur, Irk = hayvan.Irk,
            DogumTarihi = hayvan.DogumTarihi, Kilo = hayvan.Kilo,
            HayvanSahibiId = hayvan.HayvanSahibiId
        };
        await SahipleriDoldurAsync(input, cancellationToken);
        return View(input);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        [FromRoute] int id, EvcilHayvanFormViewModel input,
        CancellationToken cancellationToken)
    {
        if (await kayitlar.HayvanGetirAsync(id, cancellationToken) is null)
            return NotFound();
        if (ModelState.IsValid)
        {
            var sonuc = await kayitlar.HayvanKaydetAsync(
                id, input, cancellationToken);
            if (sonuc.Bulunamadi) return NotFound();
            if (sonuc.Basarili)
            {
                TempData["Basari"] = "Evcil hayvan bilgileri güncellendi.";
                return RedirectToAction(nameof(Details), new { id });
            }
            ModelState.HatalariEkle(sonuc);
        }

        await SahipleriDoldurAsync(input, cancellationToken);
        return View(input);
    }

    [HttpGet]
    public async Task<IActionResult> Delete(
        [FromRoute] int id, CancellationToken cancellationToken)
    {
        var hayvan = await kayitlar.HayvanGetirAsync(id, cancellationToken);
        return hayvan is null ? NotFound() : View(hayvan);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(
        [FromRoute] int id, CancellationToken cancellationToken)
    {
        var sonuc = await kayitlar.HayvanSilAsync(id, cancellationToken);
        if (sonuc.Bulunamadi) return NotFound();
        if (!sonuc.Basarili)
        {
            ModelState.HatalariEkle(sonuc);
            var hayvan = await kayitlar.HayvanGetirAsync(id, cancellationToken);
            return hayvan is null ? NotFound() : View("Delete", hayvan);
        }

        TempData["Basari"] = "Evcil hayvan silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task SahipleriDoldurAsync(
        EvcilHayvanFormViewModel input, CancellationToken cancellationToken)
    {
        var sahipler = await kayitlar.SahipSecenekleriAsync(cancellationToken);
        input.Sahipler = sahipler.Select(s =>
            new SelectListItem(s.AdSoyad, s.Id.ToString())).ToList();
    }
}
