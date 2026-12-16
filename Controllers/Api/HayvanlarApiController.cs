using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Vetsystem.Models.Api;
using Vetsystem.Services;

namespace Vetsystem.Controllers.Api;

[Route("api/v1/hayvanlar")]
public sealed class HayvanlarApiController(IApiOkumaService okumalar) : ApiControllerBase
{
    [HttpGet]
    [ProducesResponseType<SayfalanmisSonucDto<EvcilHayvanDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<SayfalanmisSonucDto<EvcilHayvanDto>>> Listele(
        [FromQuery] HayvanSorgusu sorgu, CancellationToken cancellationToken) =>
        Ok(await okumalar.HayvanlariListeleAsync(sorgu, cancellationToken));

    [HttpGet("{id:int}")]
    [ProducesResponseType<EvcilHayvanDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<EvcilHayvanDto>> Getir([Range(1, int.MaxValue)] int id,
        CancellationToken cancellationToken)
    {
        var sonuc = await okumalar.HayvanGetirAsync(id, cancellationToken);
        return sonuc is null ? Problem(statusCode: 404, title: "Kayıt bulunamadı.")
            : Ok(sonuc);
    }

    [HttpGet("{id:int}/asilar")]
    [ProducesResponseType<SayfalanmisSonucDto<AsiKaydiDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<SayfalanmisSonucDto<AsiKaydiDto>>> Asilar(
        [Range(1, int.MaxValue)] int id, [FromQuery] SaglikSorgusu sorgu,
        CancellationToken cancellationToken)
    {
        var sonuc = await okumalar.AsilariListeleAsync(id, sorgu, cancellationToken);
        return sonuc is null ? Problem(statusCode: 404, title: "Kayıt bulunamadı.")
            : Ok(sonuc);
    }

    [HttpGet("{id:int}/muayeneler")]
    [ProducesResponseType<SayfalanmisSonucDto<MuayeneKaydiDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<SayfalanmisSonucDto<MuayeneKaydiDto>>> Muayeneler(
        [Range(1, int.MaxValue)] int id, [FromQuery] MuayeneSorgusu sorgu,
        CancellationToken cancellationToken)
    {
        var sonuc = await okumalar.MuayeneleriListeleAsync(id, sorgu, cancellationToken);
        return sonuc is null ? Problem(statusCode: 404, title: "Kayıt bulunamadı.")
            : Ok(sonuc);
    }
}
