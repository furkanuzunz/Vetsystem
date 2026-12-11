using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vetsystem.Models;
using Vetsystem.Security;
using Vetsystem.Services;

namespace Vetsystem.Controllers;

[Authorize(Roles = Roller.Admin + "," + Roller.Veteriner + "," + Roller.Uye)]
public class KlinikHastalarController(IKlinikHastaService hastalar) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int? evcilHayvanId,
        CancellationToken cancellationToken) =>
        View(new KlinikHastaListeViewModel(evcilHayvanId,
            await hastalar.ListeleAsync(evcilHayvanId, cancellationToken)));

    [HttpGet]
    public async Task<IActionResult> Details([FromRoute] int id,
        CancellationToken cancellationToken)
    {
        var ozet = await hastalar.HayvanOzetiGetirAsync(id, cancellationToken);
        return ozet is null ? NotFound() : View(ozet);
    }

    [Authorize(Roles = Roller.Admin), HttpGet]
    public async Task<IActionResult> Create(int? evcilHayvanId,
        CancellationToken cancellationToken)
    {
        var input = new KlinikHastaFormViewModel
            { EvcilHayvanId = evcilHayvanId ?? 0 };
        input.Secenekler = await hastalar
            .BaglamaSecenekleriGetirAsync(cancellationToken);
        if (evcilHayvanId.HasValue && !input.Secenekler.Hayvanlar
            .Any(h => h.Id == evcilHayvanId.Value)) return NotFound();
        return View(input);
    }

    [Authorize(Roles = Roller.Admin)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(KlinikHastaFormViewModel input,
        CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            var sonuc = await hastalar.BaglaAsync(input, cancellationToken);
            if (sonuc.Bulunamadi) return NotFound();
            if (sonuc.Basarili)
            {
                TempData["Basari"] = "Hayvanın klinik sağlık dosyası açıldı.";
                return RedirectToAction(nameof(Details),
                    new { id = input.EvcilHayvanId });
            }
            ModelState.HatalariEkle(sonuc);
        }
        input.Secenekler = await hastalar
            .BaglamaSecenekleriGetirAsync(cancellationToken);
        return View(input);
    }

    [Authorize(Roles = Roller.Admin), HttpGet]
    public async Task<IActionResult> Delete([FromRoute] int id,
        [FromQuery] int klinikId, CancellationToken cancellationToken)
    {
        var bag = await hastalar.GetirAsync(id, klinikId, cancellationToken);
        return bag is null ? NotFound() : View(bag);
    }

    [Authorize(Roles = Roller.Admin)]
    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed([FromRoute] int id,
        [FromQuery] int klinikId, CancellationToken cancellationToken)
    {
        var bag = await hastalar.GetirAsync(id, klinikId, cancellationToken);
        if (bag is null) return NotFound();
        var sonuc = await hastalar.AyirAsync(id, klinikId, cancellationToken);
        if (sonuc.Bulunamadi) return NotFound();
        if (!sonuc.Basarili)
        {
            ModelState.HatalariEkle(sonuc);
            return View("Delete", bag);
        }
        TempData["Basari"] = "Boş klinik sağlık dosyası bağlantısı kaldırıldı.";
        return RedirectToAction(nameof(Index));
    }
}
