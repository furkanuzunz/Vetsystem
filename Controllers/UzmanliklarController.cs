using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vetsystem.Models.InputModels;
using Vetsystem.Services;
using Vetsystem.Security;

namespace Vetsystem.Controllers;

[Authorize(Roles = Roller.Admin)]
public class UzmanliklarController(IVeterinerYonetimService yonetim) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        View(await yonetim.UzmanliklariListeleAsync(cancellationToken));

    [HttpGet]
    public async Task<IActionResult> Details([FromRoute] int id,
        CancellationToken cancellationToken)
    {
        var uzmanlik = await yonetim.UzmanlikGetirAsync(id, cancellationToken);
        return uzmanlik is null ? NotFound() : View(uzmanlik);
    }

    [HttpGet]
    public IActionResult Create() => View(new UzmanlikInputModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(UzmanlikInputModel input,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return View(input);
        var sonuc = await yonetim.UzmanlikKaydetAsync(null, input, cancellationToken);
        if (!sonuc.Basarili)
        {
            ModelState.HatalariEkle(sonuc);
            return View(input);
        }
        TempData["Basari"] = "Uzmanlık alanı kaydedildi.";
        return RedirectToAction(nameof(Details), new { id = sonuc.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Edit([FromRoute] int id,
        CancellationToken cancellationToken)
    {
        var uzmanlik = await yonetim.UzmanlikGetirAsync(id, cancellationToken);
        return uzmanlik is null ? NotFound() : View(new UzmanlikInputModel
            { Ad = uzmanlik.Ad, Aciklama = uzmanlik.Aciklama });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int id,
        UzmanlikInputModel input, CancellationToken cancellationToken)
    {
        if (await yonetim.UzmanlikGetirAsync(id, cancellationToken) is null)
            return NotFound();
        if (!ModelState.IsValid) return View(input);
        var sonuc = await yonetim.UzmanlikKaydetAsync(id, input, cancellationToken);
        if (sonuc.Bulunamadi) return NotFound();
        if (!sonuc.Basarili)
        {
            ModelState.HatalariEkle(sonuc);
            return View(input);
        }
        TempData["Basari"] = "Uzmanlık alanı güncellendi.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpGet]
    public async Task<IActionResult> Delete([FromRoute] int id,
        CancellationToken cancellationToken)
    {
        var uzmanlik = await yonetim.UzmanlikGetirAsync(id, cancellationToken);
        return uzmanlik is null ? NotFound() : View(uzmanlik);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed([FromRoute] int id,
        CancellationToken cancellationToken)
    {
        var sonuc = await yonetim.UzmanlikSilAsync(id, cancellationToken);
        if (sonuc.Bulunamadi) return NotFound();
        if (!sonuc.Basarili)
        {
            ModelState.HatalariEkle(sonuc);
            var uzmanlik = await yonetim.UzmanlikGetirAsync(id, cancellationToken);
            return uzmanlik is null ? NotFound() : View("Delete", uzmanlik);
        }
        TempData["Basari"] = "Uzmanlık alanı silindi.";
        return RedirectToAction(nameof(Index));
    }
}
