using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vetsystem.Models.InputModels;
using Vetsystem.Services;

namespace Vetsystem.Controllers;

[Authorize]
public class HesapController(IHesapService hesaplar) : Controller
{
    [AllowAnonymous, HttpGet]
    public IActionResult Kayit()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction(nameof(Profil));
        return View(new KayitInputModel());
    }

    [AllowAnonymous, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Kayit(KayitInputModel input,
        CancellationToken cancellationToken)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction(nameof(Profil));
        if (ModelState.IsValid)
        {
            var sonuc = await hesaplar.KayitAsync(input, cancellationToken);
            if (sonuc.Succeeded)
            {
                TempData["Basari"] = "Üye hesabınız ve sahip profiliniz oluşturuldu.";
                return RedirectToAction(nameof(Profil));
            }
            foreach (var hata in sonuc.Errors)
                ModelState.AddModelError(string.Empty, hata.Description);
        }
        input.Parola = input.ParolaTekrar = string.Empty;
        return View(input);
    }

    [AllowAnonymous, HttpGet]
    public IActionResult Giris(string? returnUrl) =>
        View(new GirisInputModel { ReturnUrl = YerelAdres(returnUrl) });

    [AllowAnonymous, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Giris(GirisInputModel input,
        CancellationToken cancellationToken)
    {
        input.ReturnUrl = YerelAdres(input.ReturnUrl);
        ModelState.Remove(nameof(input.ReturnUrl));
        if (ModelState.IsValid)
        {
            var sonuc = await hesaplar.GirisAsync(input, cancellationToken);
            if (sonuc.Succeeded)
                return input.ReturnUrl is { } adres
                    ? LocalRedirect(adres) : RedirectToAction(nameof(Profil));
            // Bilinmeyen hesap, yanlış parola ve kilitlenme aynı mesajı alır.
            ModelState.AddModelError(string.Empty,
                "Giriş yapılamadı. Bilgilerinizi kontrol edin veya bir süre sonra tekrar deneyin.");
        }
        input.Parola = string.Empty;
        return View(input);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cikis()
    {
        await hesaplar.CikisAsync();
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public async Task<IActionResult> Profil(CancellationToken cancellationToken)
    {
        var profil = await hesaplar.ProfilGetirAsync(cancellationToken);
        return profil is null ? Challenge() : View(profil);
    }

    [AllowAnonymous, HttpGet]
    public IActionResult ErisimEngellendi()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }

    private string? YerelAdres(string? adres) =>
        !string.IsNullOrWhiteSpace(adres) && Url.IsLocalUrl(adres) ? adres : null;
}
