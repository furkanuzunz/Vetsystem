using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vetsystem.Models;
using Vetsystem.Models.Entities;
using Vetsystem.Services;
using Vetsystem.Security;

namespace Vetsystem.Controllers;

[Authorize(Policy = YetkiPolitikalari.HekimIslemleri)]
public class VeterinerlerController(IVeterinerYonetimService yonetim,
    IKlinikYonetimService klinikYonetimi) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(string? arama,
        CancellationToken cancellationToken) =>
        View(new VeterinerListeViewModel(arama,
            await klinikYonetimi.KlinikGetirAsync(cancellationToken),
            await yonetim.ListeleAsync(arama, cancellationToken)));

    [HttpGet]
    public async Task<IActionResult> Details([FromRoute] int id,
        CancellationToken cancellationToken)
    {
        var veteriner = await yonetim.GetirAsync(id, cancellationToken);
        return veteriner is null ? NotFound() : View(veteriner);
    }

    [Authorize(Roles = Roller.Admin)]
    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var klinik = await klinikYonetimi.KlinikGetirAsync(cancellationToken);
        return View(new VeterinerFormViewModel
            { KlinikId = klinik?.Id ?? 0, KlinikAdi = klinik?.Ad });
    }

    [Authorize(Roles = Roller.Admin)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VeterinerFormViewModel input,
        CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            var sonuc = await yonetim.KaydetAsync(null, input, cancellationToken);
            if (sonuc.Basarili)
            {
                TempData["Basari"] = "Veteriner hekim kaydedildi.";
                return RedirectToAction(nameof(Details), new { id = sonuc.Id });
            }
            ModelState.HatalariEkle(sonuc);
        }
        input.KlinikAdi = (await klinikYonetimi.KlinikGetirAsync(
            cancellationToken))?.Ad;
        return View(input);
    }

    [HttpGet]
    public async Task<IActionResult> Edit([FromRoute] int id,
        CancellationToken cancellationToken)
    {
        var veteriner = await yonetim.GetirAsync(id, cancellationToken);
        if (veteriner is null) return NotFound();
        return View(new VeterinerFormViewModel
        {
            Ad = veteriner.Ad, Soyad = veteriner.Soyad,
            Telefon = veteriner.Telefon, Eposta = veteriner.Eposta,
            Aciklama = veteriner.Aciklama, Aktif = veteriner.Aktif,
            KlinikId = veteriner.KlinikId, KlinikAdi = veteriner.Klinik.Ad
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int id,
        VeterinerFormViewModel input, CancellationToken cancellationToken)
    {
        var veteriner = await yonetim.GetirAsync(id, cancellationToken);
        if (veteriner is null) return NotFound();
        if (ModelState.IsValid)
        {
            var sonuc = await yonetim.KaydetAsync(id, input, cancellationToken);
            if (sonuc.Bulunamadi) return NotFound();
            if (sonuc.Basarili)
            {
                TempData["Basari"] = "Veteriner hekim bilgileri güncellendi.";
                return RedirectToAction(nameof(Details), new { id });
            }
            ModelState.HatalariEkle(sonuc);
        }
        input.KlinikAdi = veteriner.Klinik.Ad;
        return View(input);
    }

    [Authorize(Roles = Roller.Admin)]
    [HttpGet]
    public async Task<IActionResult> Delete([FromRoute] int id,
        CancellationToken cancellationToken)
    {
        var veteriner = await yonetim.GetirAsync(id, cancellationToken);
        return veteriner is null ? NotFound() : View(veteriner);
    }

    [Authorize(Roles = Roller.Admin)]
    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed([FromRoute] int id,
        CancellationToken cancellationToken)
    {
        var sonuc = await yonetim.SilAsync(id, cancellationToken);
        if (sonuc.Bulunamadi) return NotFound();
        if (!sonuc.Basarili)
        {
            ModelState.HatalariEkle(sonuc);
            var veteriner = await yonetim.GetirAsync(id, cancellationToken);
            return veteriner is null ? NotFound() : View("Delete", veteriner);
        }
        TempData["Basari"] = "Veteriner hekim silindi.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = Roller.Admin)]
    [HttpGet]
    public async Task<IActionResult> Atamalar([FromRoute] int id,
        CancellationToken cancellationToken)
    {
        var veteriner = await yonetim.GetirAsync(id, cancellationToken);
        if (veteriner is null) return NotFound();
        var model = new VeterinerAtamaFormViewModel
        {
            UzmanlikIdleri = veteriner.Uzmanliklar
                .Select(u => u.UzmanlikId).ToList(),
            HizmetIdleri = veteriner.Hizmetler.Select(h => h.HizmetId).ToList()
        };
        await AtamaSecenekleriniDoldur(model, veteriner, cancellationToken);
        return View(model);
    }

    [Authorize(Roles = Roller.Admin)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Atamalar([FromRoute] int id,
        VeterinerAtamaFormViewModel input, CancellationToken cancellationToken)
    {
        var veteriner = await yonetim.GetirAsync(id, cancellationToken);
        if (veteriner is null) return NotFound();
        if (ModelState.IsValid)
        {
            var sonuc = await yonetim.AtamalariKaydetAsync(
                id, input, cancellationToken);
            if (sonuc.Bulunamadi) return NotFound();
            if (sonuc.Basarili)
            {
                TempData["Basari"] = "Uzmanlık ve hizmet atamaları kaydedildi.";
                return RedirectToAction(nameof(Atamalar), new { id });
            }
            ModelState.HatalariEkle(sonuc);
        }
        await AtamaSecenekleriniDoldur(input, veteriner, cancellationToken);
        return View(input);
    }

    private async Task AtamaSecenekleriniDoldur(
        VeterinerAtamaFormViewModel model, Veteriner veteriner,
        CancellationToken cancellationToken)
    {
        model.Veteriner = veteriner;
        model.UzmanlikSecenekleri = await yonetim.UzmanliklariListeleAsync(
            cancellationToken);
        model.HizmetSecenekleri = (await klinikYonetimi.HizmetleriListeleAsync(
            null, cancellationToken)).Where(h => h.KlinikId == veteriner.KlinikId)
            .ToList();
    }
}
