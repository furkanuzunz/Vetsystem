using Microsoft.EntityFrameworkCore;
using Vetsystem.Data;
using Vetsystem.Models.Entities;
using Vetsystem.Models.InputModels;
using Vetsystem.Security;

namespace Vetsystem.Services;

public class YetkiliKlinikYonetimService(ApplicationDbContext context,
    KlinikYonetimService yonetim, IIstekKullanicisi kullanici) : IKlinikYonetimService
{
    private bool KimlikVar => kullanici.KimligiDogrulanmis &&
        !string.IsNullOrWhiteSpace(kullanici.KullaniciId);
    private bool Admin => KimlikVar && kullanici.RolundeMi(Roller.Admin);
    private bool Hekim => KimlikVar && kullanici.RolundeMi(Roller.Veteriner);

    public async Task<Klinik?> KlinikGetirAsync(CancellationToken cancellationToken)
    {
        if (Admin) return await yonetim.KlinikGetirAsync(cancellationToken);
        if (!Hekim) return null;
        return await context.Klinikler.AsNoTracking().Include(k => k.CalismaSaatleri)
            .SingleOrDefaultAsync(k => k.Veterinerler.Any(v =>
                v.ApplicationUserId == kullanici.KullaniciId), cancellationToken);
    }

    public Task<KayitSonucu> KlinikKaydetAsync(KlinikInputModel input,
        CancellationToken cancellationToken) => Admin
        ? yonetim.KlinikKaydetAsync(input, cancellationToken)
        : Task.FromResult(KayitSonucu.Yok());

    public Task<KayitSonucu> SaatleriKaydetAsync(int klinikId,
        HaftalikCalismaInputModel input, CancellationToken cancellationToken) => Admin
        ? yonetim.SaatleriKaydetAsync(klinikId, input, cancellationToken)
        : Task.FromResult(KayitSonucu.Yok());

    public async Task<IReadOnlyList<Hizmet>> HizmetleriListeleAsync(string? arama,
        CancellationToken cancellationToken)
    {
        if (Admin) return await yonetim.HizmetleriListeleAsync(arama, cancellationToken);
        if (!Hekim) return [];
        var query = context.Hizmetler.AsNoTracking().Include(h => h.Klinik)
            .Where(h => h.Klinik.Veterinerler.Any(v =>
                v.ApplicationUserId == kullanici.KullaniciId));
        if (!string.IsNullOrWhiteSpace(arama))
        {
            var metin = arama.Trim();
            query = query.Where(h => h.Ad.Contains(metin));
        }
        return await query.OrderBy(h => h.Ad).ThenBy(h => h.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<Hizmet?> HizmetGetirAsync(int id,
        CancellationToken cancellationToken)
    {
        if (Admin) return await yonetim.HizmetGetirAsync(id, cancellationToken);
        if (!Hekim) return null;
        return await context.Hizmetler.AsNoTracking().Include(h => h.Klinik)
            .SingleOrDefaultAsync(h => h.Id == id && h.Klinik.Veterinerler.Any(v =>
                v.ApplicationUserId == kullanici.KullaniciId), cancellationToken);
    }

    public Task<KayitSonucu> HizmetKaydetAsync(int? id, HizmetInputModel input,
        CancellationToken cancellationToken) => Admin
        ? yonetim.HizmetKaydetAsync(id, input, cancellationToken)
        : Task.FromResult(KayitSonucu.Yok());

    public Task<KayitSonucu> HizmetSilAsync(int id,
        CancellationToken cancellationToken) => Admin
        ? yonetim.HizmetSilAsync(id, cancellationToken)
        : Task.FromResult(KayitSonucu.Yok());
}
