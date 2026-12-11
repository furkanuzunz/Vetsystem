using Vetsystem.Models;
using Vetsystem.Models.InputModels;

namespace Vetsystem.Services;

public interface IAsiKaydiService
{
    Task<IReadOnlyList<AsiKaydiGorunumu>> ListeleAsync(
        int? evcilHayvanId, bool eskiTarihten, bool yaklasanlar,
        CancellationToken cancellationToken);
    Task<AsiKaydiGorunumu?> GetirAsync(
        int id, CancellationToken cancellationToken);
    Task<SaglikFormSecenekleri> SecenekleriGetirAsync(
        CancellationToken cancellationToken);
    Task<KayitSonucu> KaydetAsync(int? id, AsiKaydiInputModel input,
        CancellationToken cancellationToken);
    Task<KayitSonucu> SilAsync(int id, CancellationToken cancellationToken);
}
