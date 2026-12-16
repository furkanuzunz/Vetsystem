using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Vetsystem.Models.Api;
using Vetsystem.Services;

namespace Vetsystem.Controllers.Api;

[Route("api/v1/veterinerler")]
public sealed class VeterinerlerApiController(
    IApiOkumaService okumalar, IApiRandevuService randevular) : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType<SayfalanmisSonucDto<VeterinerDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<SayfalanmisSonucDto<VeterinerDto>>> Listele(
        [FromQuery] VeterinerSorgusu sorgu, CancellationToken cancellationToken) =>
        Ok(await okumalar.VeterinerleriListeleAsync(sorgu, cancellationToken));

    [HttpGet("{id:int}")]
    [ProducesResponseType<VeterinerDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<VeterinerDto>> Getir([Range(1, int.MaxValue)] int id,
        CancellationToken cancellationToken)
    {
        var sonuc = await okumalar.VeterinerGetirAsync(id, cancellationToken);
        return sonuc is null ? Problem(statusCode: 404, title: "Kayıt bulunamadı.")
            : Ok(sonuc);
    }

    [HttpGet("{id:int}/musaitlik")]
    [ProducesResponseType<RandevuMusaitlikDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<RandevuMusaitlikDto>> Musaitlik(
        [Range(1, int.MaxValue)] int id, [FromQuery] VeterinerMusaitlikSorgusu sorgu,
        CancellationToken cancellationToken)
    {
        // Boş saat hesabı MVC randevu ekranıyla aynı serviste, hayvan yetkisiyle yapılır.
        var sonuc = await randevular.UygunSaatlerAsync(new UygunSaatSorgusu
        {
            VeterinerId = id, EvcilHayvanId = sorgu.EvcilHayvanId,
            HizmetId = sorgu.HizmetId, Tarih = sorgu.Tarih
        }, cancellationToken);
        if (sonuc.Hata is null) return Ok(sonuc.Veri);
        if (sonuc.Hata.Bulunamadi)
            return Problem(statusCode: 404, title: "Kayıt bulunamadı.");
        var hatalar = sonuc.Hata.Hatalar.SelectMany(h =>
                h.MemberNames.DefaultIfEmpty(string.Empty).Select(alan => new
                {
                    Alan = alan.Length == 0 ? string.Empty :
                        char.ToLowerInvariant(alan[0]) + alan[1..],
                    Mesaj = h.ErrorMessage ?? "Geçersiz değer."
                }))
            .GroupBy(h => h.Alan).ToDictionary(g => g.Key,
                g => g.Select(h => h.Mesaj).Distinct().ToArray());
        return new BadRequestObjectResult(new ValidationProblemDetails(hatalar)
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "İstek doğrulanamadı.", Instance = HttpContext.Request.Path
        });
    }
}
