using Vetsystem.Models.Api;

namespace Vetsystem.Services;

public interface IApiOkumaService
{
    Task<SayfalanmisSonucDto<VeterinerDto>> VeterinerleriListeleAsync(
        VeterinerSorgusu sorgu, CancellationToken cancellationToken);
    Task<VeterinerDto?> VeterinerGetirAsync(int id,
        CancellationToken cancellationToken);
    Task<SayfalanmisSonucDto<EvcilHayvanDto>> HayvanlariListeleAsync(
        HayvanSorgusu sorgu, CancellationToken cancellationToken);
    Task<EvcilHayvanDto?> HayvanGetirAsync(int id,
        CancellationToken cancellationToken);
    Task<SayfalanmisSonucDto<AsiKaydiDto>?> AsilariListeleAsync(
        int hayvanId, SaglikSorgusu sorgu, CancellationToken cancellationToken);
    Task<SayfalanmisSonucDto<MuayeneKaydiDto>?> MuayeneleriListeleAsync(
        int hayvanId, MuayeneSorgusu sorgu, CancellationToken cancellationToken);
    Task<RandevuRaporDto?> RandevuRaporuAsync(
        RaporSorgusu sorgu, CancellationToken cancellationToken);
    Task<HizmetRaporDto?> HizmetRaporuAsync(
        RaporSorgusu sorgu, CancellationToken cancellationToken);
}
