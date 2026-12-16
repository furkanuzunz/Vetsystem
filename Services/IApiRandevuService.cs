using Vetsystem.Models.Api;

namespace Vetsystem.Services;

public interface IApiRandevuService
{
    Task<SayfalanmisSonucDto<RandevuDto>> ListeleAsync(RandevuSorgusu sorgu,
        CancellationToken cancellationToken);
    Task<RandevuDto?> GetirAsync(int id, CancellationToken cancellationToken);
    Task<KayitSonucu> OlusturAsync(RandevuOlusturDto input,
        CancellationToken cancellationToken);
    Task<(RandevuMusaitlikDto? Veri, KayitSonucu? Hata)> UygunSaatlerAsync(
        UygunSaatSorgusu sorgu, CancellationToken cancellationToken);
}
