using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vetsystem.Models;
using Vetsystem.Services;
using Vetsystem.Security;

namespace Vetsystem.Controllers;

[Authorize(Policy = YetkiPolitikalari.HekimIslemleri)]
public class MusaitliklerController(IVeterinerYonetimService yonetim) : Controller
{
    // Index ve Create için route id'si veterineri, Edit ve Delete için aralığı seçer.
    [HttpGet]
    public async Task<IActionResult> Index([FromRoute] int id,
        CancellationToken cancellationToken)
    {
        var veteriner = await yonetim.GetirAsync(id, cancellationToken);
        return veteriner is null ? NotFound() : View(veteriner);
    }

    [HttpGet]
    public async Task<IActionResult> Create([FromRoute] int id,
        CancellationToken cancellationToken)
    {
        var veteriner = await yonetim.GetirAsync(id, cancellationToken);
        return veteriner is null ? NotFound() : View(new MusaitlikFormViewModel
            { Veteriner = veteriner, Gun = DayOfWeek.Monday });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([FromRoute] int id,
        MusaitlikFormViewModel input, CancellationToken cancellationToken)
    {
        var veteriner = await yonetim.GetirAsync(id, cancellationToken);
        if (veteriner is null) return NotFound();
        if (ModelState.IsValid)
        {
            var sonuc = await yonetim.MusaitlikKaydetAsync(
                id, null, input, cancellationToken);
            if (sonuc.Bulunamadi) return NotFound();
            if (sonuc.Basarili)
            {
                TempData["Basari"] = "Haftalık saat aralığı eklendi.";
                return RedirectToAction(nameof(Index), new { id });
            }
            ModelState.HatalariEkle(sonuc);
        }
        input.Veteriner = veteriner;
        return View(input);
    }

    [HttpGet]
    public async Task<IActionResult> Edit([FromRoute] int id,
        CancellationToken cancellationToken)
    {
        var aralik = await yonetim.MusaitlikGetirAsync(id, cancellationToken);
        if (aralik is null) return NotFound();
        var veteriner = await yonetim.GetirAsync(aralik.VeterinerId,
            cancellationToken);
        return veteriner is null ? NotFound() : View(new MusaitlikFormViewModel
        {
            Veteriner = veteriner, Gun = aralik.Gun,
            BaslangicSaati = aralik.BaslangicSaati, BitisSaati = aralik.BitisSaati
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int id,
        MusaitlikFormViewModel input, CancellationToken cancellationToken)
    {
        var aralik = await yonetim.MusaitlikGetirAsync(id, cancellationToken);
        if (aralik is null) return NotFound();
        var veteriner = await yonetim.GetirAsync(aralik.VeterinerId,
            cancellationToken);
        if (veteriner is null) return NotFound();
        if (ModelState.IsValid)
        {
            var sonuc = await yonetim.MusaitlikKaydetAsync(
                veteriner.Id, id, input, cancellationToken);
            if (sonuc.Bulunamadi) return NotFound();
            if (sonuc.Basarili)
            {
                TempData["Basari"] = "Haftalık saat aralığı güncellendi.";
                return RedirectToAction(nameof(Index), new { id = veteriner.Id });
            }
            ModelState.HatalariEkle(sonuc);
        }
        input.Veteriner = veteriner;
        return View(input);
    }

    [HttpGet]
    public async Task<IActionResult> Delete([FromRoute] int id,
        CancellationToken cancellationToken)
    {
        var aralik = await yonetim.MusaitlikGetirAsync(id, cancellationToken);
        return aralik is null ? NotFound() : View(aralik);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed([FromRoute] int id,
        CancellationToken cancellationToken)
    {
        var aralik = await yonetim.MusaitlikGetirAsync(id, cancellationToken);
        if (aralik is null) return NotFound();
        var sonuc = await yonetim.MusaitlikSilAsync(id, cancellationToken);
        if (sonuc.Bulunamadi) return NotFound();
        if (!sonuc.Basarili)
        {
            ModelState.HatalariEkle(sonuc);
            return View("Delete", aralik);
        }
        TempData["Basari"] = "Haftalık saat aralığı silindi.";
        return RedirectToAction(nameof(Index), new { id = aralik.VeterinerId });
    }
}
