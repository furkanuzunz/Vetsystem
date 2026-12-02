using Vetsystem.Models.Entities;
using Vetsystem.Models.InputModels;

namespace Vetsystem.Services;

public interface IKlinikYonetimService
{
    Task<Klinik?> KlinikGetirAsync(CancellationToken cancellationToken);
    Task<KayitSonucu> KlinikKaydetAsync(KlinikInputModel input,
        CancellationToken cancellationToken);
    Task<KayitSonucu> SaatleriKaydetAsync(int klinikId,
        HaftalikCalismaInputModel input, CancellationToken cancellationToken);
    Task<IReadOnlyList<Hizmet>> HizmetleriListeleAsync(string? arama,
        CancellationToken cancellationToken);
    Task<Hizmet?> HizmetGetirAsync(int id, CancellationToken cancellationToken);
    Task<KayitSonucu> HizmetKaydetAsync(int? id, HizmetInputModel input,
        CancellationToken cancellationToken);
    Task<KayitSonucu> HizmetSilAsync(int id, CancellationToken cancellationToken);
}
