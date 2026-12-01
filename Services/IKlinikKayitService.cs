using Vetsystem.Models;
using Vetsystem.Models.Entities;
using Vetsystem.Models.InputModels;

namespace Vetsystem.Services;

public interface IKlinikKayitService
{
    Task<IReadOnlyList<HayvanSahibiSatiri>> SahipleriListeleAsync(
        string? arama, CancellationToken cancellationToken);
    Task<HayvanSahibi?> SahipGetirAsync(
        int id, CancellationToken cancellationToken);
    Task<IReadOnlyList<SahipSecenegi>> SahipSecenekleriAsync(
        CancellationToken cancellationToken);
    Task<KayitSonucu> SahipKaydetAsync(
        int? id, HayvanSahibiInputModel input,
        CancellationToken cancellationToken);
    Task<KayitSonucu> SahipSilAsync(
        int id, CancellationToken cancellationToken);
    Task<IReadOnlyList<EvcilHayvan>> HayvanlariListeleAsync(
        string? arama, CancellationToken cancellationToken);
    Task<EvcilHayvan?> HayvanGetirAsync(
        int id, CancellationToken cancellationToken);
    Task<KayitSonucu> HayvanKaydetAsync(
        int? id, EvcilHayvanInputModel input,
        CancellationToken cancellationToken);
    Task<KayitSonucu> HayvanSilAsync(
        int id, CancellationToken cancellationToken);
}
