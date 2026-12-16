using Vetsystem.Models;
using Vetsystem.Models.Entities;
using Vetsystem.Models.InputModels;

namespace Vetsystem.Services;

public interface IRandevuService
{
    Task<IReadOnlyList<RandevuGorunumu>> ListeleAsync(DateOnly? tarih,
        int? veterinerId, RandevuDurumu? durum, CancellationToken cancellationToken);
    Task<RandevuGorunumu?> GetirAsync(int id, CancellationToken cancellationToken);
    Task<RandevuSecenekleri> SecenekleriGetirAsync(int? evcilHayvanId,
        int? hizmetId, CancellationToken cancellationToken);
    Task<RandevuMusaitlikGorunumu> UygunSaatlerAsync(int evcilHayvanId,
        int hizmetId, int veterinerId, DateOnly tarih, CancellationToken cancellationToken);
    Task<KayitSonucu> OlusturAsync(RandevuInputModel input,
        CancellationToken cancellationToken);
    Task<KayitSonucu> DuzenleAsync(int id, RandevuDuzenleInputModel input,
        CancellationToken cancellationToken);
    Task<KayitSonucu> SilAsync(int id, string kayitSurumu,
        CancellationToken cancellationToken);
    Task<KayitSonucu> DurumDegistirAsync(int id, RandevuDurumu hedef,
        string? islemNotu, CancellationToken cancellationToken);
}
