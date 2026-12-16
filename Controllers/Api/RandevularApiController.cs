using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Vetsystem.Models.Api;
using Vetsystem.Models.Entities;
using Vetsystem.Security;
using Vetsystem.Services;

namespace Vetsystem.Controllers.Api;

[Route("api/v1/randevular")]
public sealed class RandevularApiController(
    IApiRandevuService apiRandevular, IRandevuService randevular) : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType<SayfalanmisSonucDto<RandevuDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<SayfalanmisSonucDto<RandevuDto>>> Listele(
        [FromQuery] RandevuSorgusu sorgu, CancellationToken cancellationToken) =>
        Ok(await apiRandevular.ListeleAsync(sorgu, cancellationToken));

    [HttpGet("{id:int}", Name = "ApiRandevuGetir")]
    [ProducesResponseType<RandevuDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RandevuDto>> Getir(int id,
        CancellationToken cancellationToken)
    {
        var result = await apiRandevular.GetirAsync(id, cancellationToken);
        return result is null ? Problem(statusCode: 404,
            title: "Kayıt bulunamadı.") : Ok(result);
    }

    [HttpGet("uygun-saatler")]
    [ProducesResponseType<RandevuMusaitlikDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RandevuMusaitlikDto>> UygunSaatler(
        [FromQuery] UygunSaatSorgusu sorgu, CancellationToken cancellationToken)
    {
        var result = await apiRandevular.UygunSaatlerAsync(sorgu, cancellationToken);
        return result.Hata is not null ? Hata(result.Hata) : Ok(result.Veri);
    }

    [HttpPost]
    [ProducesResponseType<RandevuDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<RandevuDto>> Olustur([FromBody] RandevuOlusturDto input,
        CancellationToken cancellationToken)
    {
        var result = await apiRandevular.OlusturAsync(input, cancellationToken);
        if (!result.Basarili) return Hata(result);
        var created = await apiRandevular.GetirAsync(result.Id!.Value, cancellationToken);
        if (created is null) return Problem(statusCode: 404, title: "Kayıt bulunamadı.");
        return CreatedAtRoute("ApiRandevuGetir", new { id = created.Id }, created);
    }

    [HttpPost("{id:int}/onayla")]
    [Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
    [ProducesResponseType<RandevuDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public Task<ActionResult<RandevuDto>> Onayla(int id, [FromBody] RandevuIslemDto input,
        CancellationToken cancellationToken) =>
        DurumDegistir(id, RandevuDurumu.Onaylandi, input, cancellationToken);

    [HttpPost("{id:int}/reddet")]
    [Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
    [ProducesResponseType<RandevuDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public Task<ActionResult<RandevuDto>> Reddet(int id, [FromBody] RandevuIslemDto input,
        CancellationToken cancellationToken) =>
        DurumDegistir(id, RandevuDurumu.Reddedildi, input, cancellationToken);

    [HttpPost("{id:int}/iptal-et")]
    [ProducesResponseType<RandevuDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public Task<ActionResult<RandevuDto>> IptalEt(int id, [FromBody] RandevuIslemDto input,
        CancellationToken cancellationToken) =>
        DurumDegistir(id, RandevuDurumu.IptalEdildi, input, cancellationToken);

    [HttpPost("{id:int}/tamamla")]
    [Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
    [ProducesResponseType<RandevuDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public Task<ActionResult<RandevuDto>> Tamamla(int id, [FromBody] RandevuIslemDto input,
        CancellationToken cancellationToken) =>
        DurumDegistir(id, RandevuDurumu.Tamamlandi, input, cancellationToken);

    private async Task<ActionResult<RandevuDto>> DurumDegistir(int id,
        RandevuDurumu hedef, RandevuIslemDto input, CancellationToken cancellationToken)
    {
        var result = await randevular.DurumDegistirAsync(id, hedef,
            input.IslemNotu, cancellationToken);
        if (!result.Basarili) return Hata(result);
        var changed = await apiRandevular.GetirAsync(id, cancellationToken);
        return changed is null ? Problem(statusCode: 404, title: "Kayıt bulunamadı.")
            : Ok(changed);
    }

    private ObjectResult Hata(KayitSonucu result)
    {
        if (result.Bulunamadi)
            return Problem(statusCode: 404, title: "Kayıt bulunamadı.");
        if (result.HataTuru == KayitHataTuru.Cakisma)
            return Problem(statusCode: 409, title: "Randevu işlemi mevcut durumla çelişiyor.",
                detail: string.Join(" ", result.Hatalar.Select(h => h.ErrorMessage)));
        var errors = result.Hatalar.SelectMany(h => h.MemberNames.DefaultIfEmpty(string.Empty)
                .Select(member => new { Member = member.Length == 0 ? string.Empty :
                    char.ToLowerInvariant(member[0]) + member[1..],
                    Message = h.ErrorMessage ?? "Geçersiz değer." }))
            .GroupBy(h => h.Member).ToDictionary(g => g.Key,
                g => g.Select(h => h.Message).Distinct().ToArray());
        return new BadRequestObjectResult(new ValidationProblemDetails(errors)
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "İstek doğrulanamadı.",
            Instance = HttpContext.Request.Path
        });
    }
}
