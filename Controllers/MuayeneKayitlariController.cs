using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vetsystem.Models;
using Vetsystem.Security;
using Vetsystem.Services;

namespace Vetsystem.Controllers;

[Authorize(Roles = Roller.Admin + "," + Roller.Veteriner + "," + Roller.Uye)]
public class MuayeneKayitlariController(IMuayeneKaydiService muayeneler,
    IKlinikTakvimi takvim, IRandevuService randevular) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int? evcilHayvanId,
        int? veterinerId, bool eskiTarihten, CancellationToken cancellationToken)
    {
        var kayitlar = await muayeneler.ListeleAsync(evcilHayvanId,
            veterinerId, eskiTarihten, cancellationToken);
        var secenekler = await muayeneler.SecenekleriGetirAsync(cancellationToken);
        return View(new MuayeneKaydiListeViewModel(evcilHayvanId,
            veterinerId, eskiTarihten, secenekler, kayitlar));
    }

    [HttpGet]
    public async Task<IActionResult> Details([FromRoute] int id,
        CancellationToken cancellationToken)
    {
        var kayit = await muayeneler.GetirAsync(id, cancellationToken);
        return kayit is null ? NotFound() : View(kayit);
    }

    [Authorize(Roles = Roller.Admin + "," + Roller.Veteriner), HttpGet]
    public async Task<IActionResult> RandevudanEkle([FromRoute] int id,
        CancellationToken cancellationToken)
    {
        var randevu = await randevular.GetirAsync(id, cancellationToken);
        if (randevu is null) return NotFound();
        if (!randevu.MuayeneEklenebilir) return Forbid();
        return View(new RandevuMuayeneFormViewModel { Randevu = randevu });
    }

    [Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RandevudanEkle([FromRoute] int id,
        RandevuMuayeneFormViewModel input, CancellationToken cancellationToken)
    {
        var randevu = await randevular.GetirAsync(id, cancellationToken);
        if (randevu is null) return NotFound();
        if (!randevu.MuayeneEklenebilir) return Forbid();
        if (ModelState.IsValid)
        {
            var sonuc = await muayeneler.RandevudanKaydetAsync(
                id, input, cancellationToken);
            if (sonuc.Bulunamadi) return NotFound();
            if (sonuc.Basarili)
            {
                TempData["Basari"] = "Tamamlanan randevunun muayene notu kaydedildi.";
                return RedirectToAction(nameof(Details), new { id = sonuc.Id });
            }
            ModelState.HatalariEkle(sonuc);
        }
        input.Randevu = randevu;
        return View(input);
    }

    [Authorize(Roles = Roller.Admin + "," + Roller.Veteriner), HttpGet]
    public async Task<IActionResult> Create(int? evcilHayvanId, int? klinikId,
        CancellationToken cancellationToken)
    {
        var input = new MuayeneKaydiFormViewModel
        {
            EvcilHayvanId = evcilHayvanId ?? 0, KlinikId = klinikId ?? 0,
            MuayeneTarihi = takvim.Bugun
        };
        await FormuDoldurAsync(input, cancellationToken);
        if (evcilHayvanId.HasValue && !input.Secenekler.Hayvanlar
            .Any(h => h.Id == evcilHayvanId.Value)) return NotFound();
        if (klinikId.HasValue && !input.Secenekler.Klinikler
            .Any(k => k.Id == klinikId.Value)) return NotFound();
        var hekimler = input.Secenekler.Veterinerler
            .Where(v => v.KayitIcinSecilebilir).ToList();
        if (hekimler.Count == 1) input.VeterinerId = hekimler[0].Id;
        return View(input);
    }

    [Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(MuayeneKaydiFormViewModel input,
        CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            var sonuc = await muayeneler.KaydetAsync(null, input, cancellationToken);
            if (sonuc.Bulunamadi) return NotFound();
            if (sonuc.Basarili)
            {
                TempData["Basari"] = "Geçmiş muayene kaydı oluşturuldu.";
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
        var kayit = await muayeneler.GetirAsync(id, cancellationToken);
        if (kayit is null) return NotFound();
        if (!kayit.Duzenlenebilir) return Forbid();
        var input = new MuayeneKaydiFormViewModel
        {
            Kayit = kayit, EvcilHayvanId = kayit.EvcilHayvanId,
            KlinikId = kayit.KlinikId, VeterinerId = kayit.VeterinerId,
            MuayeneTarihi = kayit.MuayeneTarihi, Sikayet = kayit.Sikayet,
            KlinikGozlem = kayit.KlinikGozlem, TaniNotu = kayit.TaniNotu,
            TedaviOneriNotu = kayit.TedaviOneriNotu
        };
        await FormuDoldurAsync(input, cancellationToken);
        return View(input);
    }

    [Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int id,
        MuayeneKaydiFormViewModel input, CancellationToken cancellationToken)
    {
        var kayit = await muayeneler.GetirAsync(id, cancellationToken);
        if (kayit is null) return NotFound();
        if (!kayit.Duzenlenebilir) return Forbid();
        if (ModelState.IsValid)
        {
            var sonuc = await muayeneler.KaydetAsync(id, input, cancellationToken);
            if (sonuc.Bulunamadi) return NotFound();
            if (sonuc.Basarili)
            {
                TempData["Basari"] = "Muayene geçmişi güncellendi.";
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
        var kayit = await muayeneler.GetirAsync(id, cancellationToken);
        return kayit is null ? NotFound() : View(kayit);
    }

    [Authorize(Roles = Roller.Admin)]
    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed([FromRoute] int id,
        CancellationToken cancellationToken)
    {
        var kayit = await muayeneler.GetirAsync(id, cancellationToken);
        if (kayit is null) return NotFound();
        var sonuc = await muayeneler.SilAsync(id, cancellationToken);
        if (sonuc.Bulunamadi) return NotFound();
        if (!sonuc.Basarili)
        {
            ModelState.HatalariEkle(sonuc);
            return View("Delete", kayit);
        }
        TempData["Basari"] = "Muayene geçmişi kaydı silindi.";
        return RedirectToAction(nameof(Index),
            new { evcilHayvanId = kayit.EvcilHayvanId });
    }

    private async Task FormuDoldurAsync(MuayeneKaydiFormViewModel input,
        CancellationToken cancellationToken)
    {
        input.Secenekler = await muayeneler.SecenekleriGetirAsync(cancellationToken);
        input.Bugun = takvim.Bugun;
    }
}
