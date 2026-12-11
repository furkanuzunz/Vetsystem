using Vetsystem.Models;
using Vetsystem.Models.InputModels;

namespace Vetsystem.Services;

public interface IKlinikHastaService
{
    Task<IReadOnlyList<KlinikHastaSatiri>> ListeleAsync(
        int? evcilHayvanId, CancellationToken cancellationToken);
    Task<KlinikHastaSatiri?> GetirAsync(int evcilHayvanId, int klinikId,
        CancellationToken cancellationToken);
    Task<SaglikFormSecenekleri> BaglamaSecenekleriGetirAsync(
        CancellationToken cancellationToken);
    Task<KayitSonucu> BaglaAsync(KlinikHastaInputModel input,
        CancellationToken cancellationToken);
    Task<KayitSonucu> AyirAsync(int evcilHayvanId, int klinikId,
        CancellationToken cancellationToken);
    Task<HayvanSaglikOzeti?> HayvanOzetiGetirAsync(
        int evcilHayvanId, CancellationToken cancellationToken);
}
