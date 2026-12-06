using Microsoft.AspNetCore.Identity;
using Vetsystem.Models;
using Vetsystem.Models.InputModels;

namespace Vetsystem.Services;

public interface IHesapService
{
    Task<IdentityResult> KayitAsync(KayitInputModel input,
        CancellationToken cancellationToken);
    Task<SignInResult> GirisAsync(GirisInputModel input,
        CancellationToken cancellationToken);
    Task CikisAsync();
    Task<HesapProfilViewModel?> ProfilGetirAsync(
        CancellationToken cancellationToken);
}
