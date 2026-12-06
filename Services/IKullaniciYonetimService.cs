using Vetsystem.Models;

namespace Vetsystem.Services;

public interface IKullaniciYonetimService
{
    Task<IReadOnlyList<KullaniciSatiri>> ListeleAsync(CancellationToken ct);
    Task<KullaniciYetkiFormViewModel?> GetirAsync(string id, CancellationToken ct);
    Task<KayitSonucu> KaydetAsync(string id, KullaniciYetkiInputModel input,
        CancellationToken ct);
}
