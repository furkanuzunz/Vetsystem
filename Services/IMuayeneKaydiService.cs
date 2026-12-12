using Vetsystem.Models;
using Vetsystem.Models.InputModels;

namespace Vetsystem.Services;

public interface IMuayeneKaydiService
{
    Task<IReadOnlyList<MuayeneKaydiGorunumu>> ListeleAsync(
        int? evcilHayvanId, int? veterinerId, bool eskiTarihten,
        CancellationToken cancellationToken);
    Task<MuayeneKaydiGorunumu?> GetirAsync(
        int id, CancellationToken cancellationToken);
    Task<SaglikFormSecenekleri> SecenekleriGetirAsync(
        CancellationToken cancellationToken);
    Task<KayitSonucu> KaydetAsync(int? id, MuayeneKaydiInputModel input,
        CancellationToken cancellationToken);
    Task<KayitSonucu> SilAsync(int id, CancellationToken cancellationToken);
    Task<KayitSonucu> RandevudanKaydetAsync(int randevuId,
        RandevuMuayeneInputModel input, CancellationToken cancellationToken);
}
