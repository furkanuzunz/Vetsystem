using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vetsystem.Models;
using Vetsystem.Models.Entities;
using Vetsystem.Security;
using Vetsystem.Services;

namespace Vetsystem.Controllers;

[Authorize(Roles = Roller.Admin + "," + Roller.Veteriner + "," + Roller.Uye)]
public class RandevularController(IRandevuService randevular,
    IKlinikTakvimi takvim) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(DateOnly? tarih, int? veterinerId,
        RandevuDurumu? durum, CancellationToken cancellationToken)
    {
        var kayitlar = await randevular.ListeleAsync(tarih,
            veterinerId, durum, cancellationToken);
        var secenekler = await randevular.SecenekleriGetirAsync(
            null, null, cancellationToken);
        // Eski randevudaki pasif hekim de liste filtresinde seçilebilsin.
        var hekimler = secenekler.Veterinerler.Concat(kayitlar.Select(k =>
                new RandevuVeterinerSecenegi(k.VeterinerId, k.KlinikId,
                    k.VeterinerAdi)))
            .DistinctBy(v => v.Id).OrderBy(v => v.Ad).ToList();
        secenekler = secenekler with { Veterinerler = hekimler };
        return View(new RandevuListeViewModel(tarih, veterinerId,
            durum, secenekler, kayitlar));
    }

    [HttpGet]
    public async Task<IActionResult> Details([FromRoute] int id,
        CancellationToken cancellationToken)
    {
        var kayit = await randevular.GetirAsync(id, cancellationToken);
        return kayit is null ? NotFound() : View(kayit);
    }

    [Authorize(Roles = Roller.Admin + "," + Roller.Uye), HttpGet]
    public async Task<IActionResult> Create(int? evcilHayvanId, int? hizmetId,
        int? veterinerId, DateOnly? randevuTarihi,
        CancellationToken cancellationToken)
    {
        var input = new RandevuFormViewModel
        {
            EvcilHayvanId = evcilHayvanId ?? 0, HizmetId = hizmetId ?? 0,
            VeterinerId = veterinerId ?? 0,
            RandevuTarihi = randevuTarihi ?? takvim.Bugun
        };
        await FormuDoldurAsync(input, cancellationToken);
        if (evcilHayvanId.HasValue && !input.Secenekler.Hayvanlar
            .Any(h => h.Id == evcilHayvanId.Value)) return NotFound();
        return View(input);
    }

    [Authorize(Roles = Roller.Admin + "," + Roller.Uye)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(RandevuFormViewModel input,
        CancellationToken cancellationToken)
    {
        if (ModelState.IsValid)
        {
            var sonuc = await randevular.OlusturAsync(input, cancellationToken);
            if (sonuc.Bulunamadi) return NotFound();
            if (sonuc.Basarili)
            {
                TempData["Basari"] = "Randevu talebi oluşturuldu. Onay bekleniyor.";
                return RedirectToAction(nameof(Details), new { id = sonuc.Id });
            }
            ModelState.HatalariEkle(sonuc);
        }
        await FormuDoldurAsync(input, cancellationToken);
        return View(input);
    }

    [Authorize(Roles = Roller.Admin + "," + Roller.Veteriner), HttpGet]
    public Task<IActionResult> Onayla([FromRoute] int id,
        CancellationToken cancellationToken) => IslemFormuAsync(id,
        nameof(Onayla), "Randevuyu onayla", "Bu talebi onaylamak istiyor musunuz?",
        k => k.Onaylanabilir, cancellationToken);

    [HttpGet]
    public async Task<IActionResult> Edit([FromRoute] int id,
        CancellationToken cancellationToken)
    {
        var row = await randevular.GetirAsync(id, cancellationToken);
        if (row is null) return NotFound();
        if (!row.Duzenlenebilir) return StatusCode(409,
            "Bu randevu düzenlenemez. Yalnız gelecekteki onay bekleyen talepler değiştirilebilir.");
        var input = new RandevuDuzenleViewModel { Id = id,
            EvcilHayvanId = row.EvcilHayvanId, HizmetId = row.HizmetId,
            VeterinerId = row.VeterinerId, RandevuTarihi = row.RandevuTarihi,
            BaslangicSaati = row.BaslangicSaati, Aciklama = row.Aciklama,
            KayitSurumu = row.KayitSurumu };
        await DuzenlemeFormunuDoldurAsync(input, id, cancellationToken);
        return View(input);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit([FromRoute] int id,
        RandevuDuzenleViewModel input, CancellationToken cancellationToken)
    {
        var row = await randevular.GetirAsync(id, cancellationToken);
        if (row is null) return NotFound();
        if (!row.Duzenlenebilir) return StatusCode(409, "Bu randevu artık düzenlenebilir durumda değil.");
        if (ModelState.IsValid)
        {
            var result = await randevular.DuzenleAsync(id, input, cancellationToken);
            if (result.Bulunamadi) return NotFound();
            if (result.Basarili)
            {
                TempData["Basari"] = "Randevu güncellendi. Onay bekleniyor.";
                return RedirectToAction(nameof(Details), new { id });
            }
            if (result.HataTuru == KayitHataTuru.Cakisma) Response.StatusCode = 409;
            ModelState.HatalariEkle(result);
        }
        await DuzenlemeFormunuDoldurAsync(input, id, cancellationToken);
        return View(input);
    }

    [Authorize(Roles = Roller.Admin), HttpGet]
    public async Task<IActionResult> Delete([FromRoute] int id,
        CancellationToken cancellationToken)
    {
        var row = await randevular.GetirAsync(id, cancellationToken);
        if (row is null) return NotFound();
        if (!row.Silinebilir) return StatusCode(409,
            "Yalnız iptal edilmiş veya reddedilmiş, muayeneye bağlı olmayan kayıt silinebilir.");
        return View(new RandevuSilViewModel { Kayit = row, KayitSurumu = row.KayitSurumu });
    }

    [Authorize(Roles = Roller.Admin), HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete([FromRoute] int id,
        RandevuSilViewModel input, CancellationToken cancellationToken)
    {
        var row = await randevular.GetirAsync(id, cancellationToken);
        if (row is null) return NotFound();
        if (ModelState.IsValid)
        {
            var result = await randevular.SilAsync(id, input.KayitSurumu, cancellationToken);
            if (result.Bulunamadi) return NotFound();
            if (result.Basarili)
            {
                TempData["Basari"] = "Randevu kalıcı olarak silindi.";
                return RedirectToAction(nameof(Index));
            }
            if (result.HataTuru == KayitHataTuru.Cakisma) Response.StatusCode = 409;
            ModelState.HatalariEkle(result);
        }
        input.Kayit = row;
        return View(input);
    }

    private async Task DuzenlemeFormunuDoldurAsync(RandevuDuzenleViewModel input,
        int id, CancellationToken cancellationToken)
    {
        input.Id = id;
        input.Bugun = takvim.Bugun;
        input.Secenekler = await randevular.SecenekleriGetirAsync(null, null, cancellationToken);
    }

    [Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Onayla([FromRoute] int id,
        RandevuIslemFormViewModel input, CancellationToken cancellationToken) =>
        IslemKaydetAsync(id, input, RandevuDurumu.Onaylandi, nameof(Onayla),
            "Randevuyu onayla", "Bu talebi onaylamak istiyor musunuz?",
            k => k.Onaylanabilir, cancellationToken);

    [Authorize(Roles = Roller.Admin + "," + Roller.Veteriner), HttpGet]
    public Task<IActionResult> Reddet([FromRoute] int id,
        CancellationToken cancellationToken) => IslemFormuAsync(id,
        nameof(Reddet), "Randevuyu reddet", "Bu talebi reddetmek istiyor musunuz?",
        k => k.Reddedilebilir, cancellationToken);

    [Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Reddet([FromRoute] int id,
        RandevuIslemFormViewModel input, CancellationToken cancellationToken) =>
        IslemKaydetAsync(id, input, RandevuDurumu.Reddedildi, nameof(Reddet),
            "Randevuyu reddet", "Bu talebi reddetmek istiyor musunuz?",
            k => k.Reddedilebilir, cancellationToken);

    [HttpGet]
    public Task<IActionResult> IptalEt([FromRoute] int id,
        CancellationToken cancellationToken) => IslemFormuAsync(id,
        nameof(IptalEt), "Randevuyu iptal et",
        "Bu randevuyu iptal etmek istiyor musunuz? Geçmiş kaydı korunur.",
        k => k.IptalEdilebilir, cancellationToken);

    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> IptalEt([FromRoute] int id,
        RandevuIslemFormViewModel input, CancellationToken cancellationToken) =>
        IslemKaydetAsync(id, input, RandevuDurumu.IptalEdildi, nameof(IptalEt),
            "Randevuyu iptal et",
            "Bu randevuyu iptal etmek istiyor musunuz? Geçmiş kaydı korunur.",
            k => k.IptalEdilebilir, cancellationToken);

    [Authorize(Roles = Roller.Admin + "," + Roller.Veteriner), HttpGet]
    public Task<IActionResult> Tamamla([FromRoute] int id,
        CancellationToken cancellationToken) => IslemFormuAsync(id,
        nameof(Tamamla), "Randevuyu tamamla",
        "Gerçekleşen muayeneyi tamamlandı olarak işaretlemek istiyor musunuz?",
        k => k.Tamamlanabilir, cancellationToken);

    [Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> Tamamla([FromRoute] int id,
        RandevuIslemFormViewModel input, CancellationToken cancellationToken) =>
        IslemKaydetAsync(id, input, RandevuDurumu.Tamamlandi, nameof(Tamamla),
            "Randevuyu tamamla",
            "Gerçekleşen muayeneyi tamamlandı olarak işaretlemek istiyor musunuz?",
            k => k.Tamamlanabilir, cancellationToken);

    private async Task FormuDoldurAsync(RandevuFormViewModel input,
        CancellationToken cancellationToken)
    {
        input.Secenekler = await randevular.SecenekleriGetirAsync(
            input.EvcilHayvanId > 0 ? input.EvcilHayvanId : null,
            input.HizmetId > 0 ? input.HizmetId : null, cancellationToken);
        input.Bugun = takvim.Bugun;
        if (input.EvcilHayvanId > 0 && input.HizmetId > 0 &&
            input.VeterinerId > 0 && input.RandevuTarihi.HasValue)
            input.Musaitlik = await randevular.UygunSaatlerAsync(
                input.EvcilHayvanId, input.HizmetId, input.VeterinerId,
                input.RandevuTarihi.Value, cancellationToken);
    }

    private async Task<IActionResult> IslemFormuAsync(int id, string action,
        string baslik, string aciklama, Func<RandevuGorunumu, bool> izin,
        CancellationToken cancellationToken)
    {
        var kayit = await randevular.GetirAsync(id, cancellationToken);
        if (kayit is null) return NotFound();
        if (!izin(kayit)) return Forbid();
        return View("Islem", new RandevuIslemFormViewModel
        { Kayit = kayit, IslemAction = action, IslemAdi = baslik, Aciklama = aciklama });
    }

    private async Task<IActionResult> IslemKaydetAsync(int id,
        RandevuIslemFormViewModel input, RandevuDurumu hedef, string action,
        string baslik, string aciklama, Func<RandevuGorunumu, bool> izin,
        CancellationToken cancellationToken)
    {
        var kayit = await randevular.GetirAsync(id, cancellationToken);
        if (kayit is null) return NotFound();
        if (!izin(kayit)) return Forbid();
        if (ModelState.IsValid)
        {
            var sonuc = await randevular.DurumDegistirAsync(
                id, hedef, input.IslemNotu, cancellationToken);
            if (sonuc.Bulunamadi) return NotFound();
            if (sonuc.Basarili)
            {
                TempData["Basari"] = "Randevu durumu güncellendi.";
                return RedirectToAction(nameof(Details), new { id });
            }
            ModelState.HatalariEkle(sonuc);
        }
        input.Kayit = kayit;
        input.IslemAction = action;
        input.IslemAdi = baslik;
        input.Aciklama = aciklama;
        return View("Islem", input);
    }
}
