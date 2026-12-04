using Vetsystem.Models;
using Vetsystem.Models.Entities;
using Vetsystem.Models.InputModels;

namespace Vetsystem.Services;

public interface IVeterinerYonetimService
{
    Task<IReadOnlyList<Veteriner>> ListeleAsync(string? arama,
        CancellationToken cancellationToken);
    Task<Veteriner?> GetirAsync(int id, CancellationToken cancellationToken);
    Task<KayitSonucu> KaydetAsync(int? id, VeterinerInputModel input,
        CancellationToken cancellationToken);
    Task<KayitSonucu> SilAsync(int id, CancellationToken cancellationToken);
    Task<KayitSonucu> AtamalariKaydetAsync(int id, VeterinerAtamaInputModel input,
        CancellationToken cancellationToken);
    Task<IReadOnlyList<Uzmanlik>> UzmanliklariListeleAsync(
        CancellationToken cancellationToken);
    Task<Uzmanlik?> UzmanlikGetirAsync(int id, CancellationToken cancellationToken);
    Task<KayitSonucu> UzmanlikKaydetAsync(int? id, UzmanlikInputModel input,
        CancellationToken cancellationToken);
    Task<KayitSonucu> UzmanlikSilAsync(int id, CancellationToken cancellationToken);
    Task<VeterinerMusaitlik?> MusaitlikGetirAsync(int id,
        CancellationToken cancellationToken);
    Task<KayitSonucu> MusaitlikKaydetAsync(int veterinerId, int? id,
        MusaitlikInputModel input, CancellationToken cancellationToken);
    Task<KayitSonucu> MusaitlikSilAsync(int id, CancellationToken cancellationToken);
    Task<IReadOnlyList<Veteriner>> HizmetiSunanVeterinerleriGetirAsync(int hizmetId,
        CancellationToken cancellationToken);
    Task<VeterinerGunlukPlan?> GunlukPlanGetirAsync(int veterinerId, DateOnly tarih,
        int? hizmetId, CancellationToken cancellationToken);
}
