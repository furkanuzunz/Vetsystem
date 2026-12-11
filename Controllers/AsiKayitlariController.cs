using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vetsystem.Models;
using Vetsystem.Security;
using Vetsystem.Services;

namespace Vetsystem.Controllers;

[Authorize(Roles = Roller.Admin + "," + Roller.Veteriner + "," + Roller.Uye)]
public class AsiKayitlariController(IAsiKaydiService asilar,
    IKlinikTakvimi takvim) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int? evcilHayvanId,
        bool eskiTarihten, bool yaklasanlar, CancellationToken cancellationToken)
    {
        var kayitlar = await asilar.ListeleAsync(evcilHayvanId,
            eskiTarihten, yaklasanlar, cancellationToken);
        var secenekler = await asilar.SecenekleriGetirAsync(cancellationToken);
        return View(new AsiKaydiListeViewModel(evcilHayvanId,
            eskiTarihten, yaklasanlar, secenekler, kayitlar));
    }

    [HttpGet]
    public async Task<IActionResult> Details([FromRoute] int id,
        CancellationToken cancellationToken)
    {
        var kayit = await asilar.GetirAsync(id, cancellationToken);
        return kayit is null ? NotFound() : View(kayit);
    }

    [Authorize(Roles = Roller.Admin + "," + Roller.Veteriner), HttpGet]
    public async Task<IActionResult> Create(int? evcilHayvanId, int? klinikId,
        CancellationToken cancellationToken)
    {
        var input = new AsiKaydiFormViewModel
        {
            EvcilHayvanId = evcilHayvanId ?? 0, KlinikId = klinikId ?? 0,
            UygulamaTarihi = takvim.Bugun
        };
        await FormuDoldurAsync(input, cancellationToken);
        if (evcilHayvanId.HasValue && !input.Secenekler.Hayvanlar
            .Any(h => h.Id == evcilHayvanId.Value)) return NotFound();
        if (klinikId.HasValue && !input.Secenekler.Klinikler
            .Any(k => k.Id == klinikId.Value)) return NotFound();
        return View(input);
    }

    [Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AsiKaydiFormViewModel input,
        CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            var sonuc = await asilar.KaydetAsync(null, input, cancellationToken);
            if (sonuc.Bulunamadi) return NotFound();
            if (sonuc.Basarili)
            {
                TempData["Basari"] = "Aşı kaydı oluşturuldu.";
                return RedirectToAction(nameof(Details), new { id = sonuc.Id });
            }
            ModelState.HatalariEkle(sonuc);
        }
        await FormuDoldurAsync(input, cancellationToken);
        return View(input);
    }

    [Authorize(Roles = Roller.Admin + "," + Roller.Veteriner), HttpGet]
    public async Task<IActionResult> Edit([FromRoute] int id,
        CancellationToken cancellationToken)
    {
        var kayit = await asilar.GetirAsync(id, cancellationToken);
        if (kayit is null) return NotFound();
        if (!kayit.Duzenlenebilir) return Forbid();
        var input = new AsiKaydiFormViewModel
        {
            Kayit = kayit, EvcilHayvanId = kayit.EvcilHayvanId,
            KlinikId = kayit.KlinikId, AsiAdi = kayit.AsiAdi,
            UygulamaTarihi = kayit.UygulamaTarihi,
            SonrakiDozTarihi = kayit.SonrakiDozTarihi,
            Aciklama = kayit.Aciklama
        };
        await FormuDoldurAsync(input, cancellationToken);
        return View(input);
    }

    [Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int id,
        AsiKaydiFormViewModel input, CancellationToken cancellationToken)
    {
        var kayit = await asilar.GetirAsync(id, cancellationToken);
        if (kayit is null) return NotFound();
        if (!kayit.Duzenlenebilir) return Forbid();
        if (ModelState.IsValid)
        {
            var sonuc = await asilar.KaydetAsync(id, input, cancellationToken);
            if (sonuc.Bulunamadi) return NotFound();
            if (sonuc.Basarili)
            {
                TempData["Basari"] = "Aşı kaydı güncellendi.";
                return RedirectToAction(nameof(Details), new { id });
            }
            ModelState.HatalariEkle(sonuc);
        }
        input.Kayit = kayit;
        await FormuDoldurAsync(input, cancellationToken);
        return View(input);
    }

    [Authorize(Roles = Roller.Admin), HttpGet]
    public async Task<IActionResult> Delete([FromRoute] int id,
        CancellationToken cancellationToken)
    {
        var kayit = await asilar.GetirAsync(id, cancellationToken);
        return kayit is null ? NotFound() : View(kayit);
    }

    [Authorize(Roles = Roller.Admin)]
    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed([FromRoute] int id,
        CancellationToken cancellationToken)
    {
        var kayit = await asilar.GetirAsync(id, cancellationToken);
        if (kayit is null) return NotFound();
        var sonuc = await asilar.SilAsync(id, cancellationToken);
        if (sonuc.Bulunamadi) return NotFound();
        if (!sonuc.Basarili)
        {
            ModelState.HatalariEkle(sonuc);
            return View("Delete", kayit);
        }
        TempData["Basari"] = "Aşı kaydı silindi.";
        return RedirectToAction(nameof(Index),
            new { evcilHayvanId = kayit.EvcilHayvanId });
    }

    private async Task FormuDoldurAsync(AsiKaydiFormViewModel input,
        CancellationToken cancellationToken)
    {
        input.Secenekler = await asilar.SecenekleriGetirAsync(cancellationToken);
        input.Bugun = takvim.Bugun;
    }
}
