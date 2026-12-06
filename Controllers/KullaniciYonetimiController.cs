using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vetsystem.Models;
using Vetsystem.Security;
using Vetsystem.Services;

namespace Vetsystem.Controllers;

[Authorize(Roles = Roller.Admin)]
public class KullaniciYonetimiController(IKullaniciYonetimService service) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct) =>
        View(await service.ListeleAsync(ct));

    [HttpGet]
    public async Task<IActionResult> Edit([FromRoute] string id, CancellationToken ct)
    {
        var model = await service.GetirAsync(id, ct);
        return model is null ? NotFound() : View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] string id,
        KullaniciYetkiFormViewModel input, CancellationToken ct)
    {
        var current = await service.GetirAsync(id, ct);
        if (current is null) return NotFound();
        if (ModelState.IsValid)
        {
            var result = await service.KaydetAsync(id, input, ct);
            if (result.Bulunamadi) return NotFound();
            if (result.Basarili)
            {
                TempData["Basari"] = "Rol ve profil bağları kaydedildi. " +
                    "İlgili kullanıcı yeniden giriş yapmalıdır.";
                return RedirectToAction(nameof(Index));
            }
            ModelState.HatalariEkle(result);
        }
        input.KullaniciAdi = current.KullaniciAdi;
        input.Sahipler = current.Sahipler;
        input.Hekimler = current.Hekimler;
        return View(input);
    }
}
