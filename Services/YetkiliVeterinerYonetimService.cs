using Microsoft.EntityFrameworkCore;
using Vetsystem.Data;
using Vetsystem.Models;
using Vetsystem.Models.Entities;
using Vetsystem.Models.InputModels;
using Vetsystem.Security;

namespace Vetsystem.Services;

public class YetkiliVeterinerYonetimService(ApplicationDbContext context,
    VeterinerYonetimService yonetim, IIstekKullanicisi kullanici)
    : IVeterinerYonetimService
{
    private bool KimlikVar => kullanici.KimligiDogrulanmis &&
        !string.IsNullOrWhiteSpace(kullanici.KullaniciId);
    private bool Admin => KimlikVar && kullanici.RolundeMi(Roller.Admin);
    private bool Hekim => KimlikVar && kullanici.RolundeMi(Roller.Veteriner);

    public async Task<IReadOnlyList<Veteriner>> ListeleAsync(string? arama,
        CancellationToken cancellationToken)
    {
        if (Admin) return await yonetim.ListeleAsync(arama, cancellationToken);
        if (!Hekim) return [];
        var query = context.Veterinerler.AsNoTracking().Include(v => v.Klinik)
            .Include(v => v.Uzmanliklar).ThenInclude(a => a.Uzmanlik)
            .Where(v => v.ApplicationUserId == kullanici.KullaniciId).AsSingleQuery();
        if (!string.IsNullOrWhiteSpace(arama))
        {
            var metin = arama.Trim();
            query = query.Where(v => (v.Ad + " " + v.Soyad).Contains(metin) ||
                v.Uzmanliklar.Any(a => a.Uzmanlik.Ad.Contains(metin)));
        }
        return await query.OrderBy(v => v.Ad).ThenBy(v => v.Soyad)
            .ThenBy(v => v.Id).ToListAsync(cancellationToken);
    }

    public async Task<Veteriner?> GetirAsync(int id, CancellationToken cancellationToken)
    {
        if (!Admin && !Hekim) return null;
        var veteriner = await yonetim.GetirAsync(id, cancellationToken);
        if (Admin) return veteriner;
        if (veteriner?.ApplicationUserId != kullanici.KullaniciId) return null;
        // Split sorgular arasında yönetici hesap bağını değiştirmiş olabilir.
        return await HekimBenimAsync(id, cancellationToken) ? veteriner : null;
    }

    public Task<KayitSonucu> KaydetAsync(int? id, VeterinerInputModel input,
        CancellationToken cancellationToken)
    {
        if (Admin) return yonetim.KaydetAsync(id, input, cancellationToken);
        if (!Hekim || id is null) return Task.FromResult(KayitSonucu.Yok());
        return YetkiliIslem.YazAsync(context, async () =>
        {
            var veteriner = await context.Veterinerler.AsNoTracking()
                .SingleOrDefaultAsync(v => v.Id == id &&
                    v.ApplicationUserId == kullanici.KullaniciId, cancellationToken);
            if (veteriner is null) return KayitSonucu.Yok();
            var izinli = new VeterinerInputModel
            {
                Ad = input.Ad, Soyad = input.Soyad, Telefon = input.Telefon,
                Eposta = input.Eposta, Aciklama = input.Aciklama,
                KlinikId = veteriner.KlinikId, Aktif = veteriner.Aktif
            };
            return await yonetim.KaydetAsync(id, izinli, cancellationToken);
        }, cancellationToken);
    }

    public Task<KayitSonucu> SilAsync(int id, CancellationToken cancellationToken) =>
        Admin ? yonetim.SilAsync(id, cancellationToken)
            : Task.FromResult(KayitSonucu.Yok());

    public Task<KayitSonucu> AtamalariKaydetAsync(int id,
        VeterinerAtamaInputModel input, CancellationToken cancellationToken) =>
        Admin ? yonetim.AtamalariKaydetAsync(id, input, cancellationToken)
            : Task.FromResult(KayitSonucu.Yok());

    public Task<IReadOnlyList<Uzmanlik>> UzmanliklariListeleAsync(
        CancellationToken cancellationToken) => Admin
        ? yonetim.UzmanliklariListeleAsync(cancellationToken)
        : Task.FromResult<IReadOnlyList<Uzmanlik>>([]);

    public Task<Uzmanlik?> UzmanlikGetirAsync(int id,
        CancellationToken cancellationToken) => Admin
        ? yonetim.UzmanlikGetirAsync(id, cancellationToken)
        : Task.FromResult<Uzmanlik?>(null);

    public Task<KayitSonucu> UzmanlikKaydetAsync(int? id, UzmanlikInputModel input,
        CancellationToken cancellationToken) => Admin
        ? yonetim.UzmanlikKaydetAsync(id, input, cancellationToken)
        : Task.FromResult(KayitSonucu.Yok());

    public Task<KayitSonucu> UzmanlikSilAsync(int id,
        CancellationToken cancellationToken) => Admin
        ? yonetim.UzmanlikSilAsync(id, cancellationToken)
        : Task.FromResult(KayitSonucu.Yok());

    public async Task<VeterinerMusaitlik?> MusaitlikGetirAsync(int id,
        CancellationToken cancellationToken)
    {
        if (!Admin && !Hekim) return null;
        var aralik = await yonetim.MusaitlikGetirAsync(id, cancellationToken);
        return Admin || aralik?.Veteriner.ApplicationUserId == kullanici.KullaniciId
            ? aralik : null;
    }

    public Task<KayitSonucu> MusaitlikKaydetAsync(int veterinerId, int? id,
        MusaitlikInputModel input, CancellationToken cancellationToken)
    {
        if (Admin) return yonetim.MusaitlikKaydetAsync(
            veterinerId, id, input, cancellationToken);
        if (!Hekim) return Task.FromResult(KayitSonucu.Yok());
        return YetkiliIslem.YazAsync(context, async () =>
            await HekimBenimAsync(veterinerId, cancellationToken)
                ? await yonetim.MusaitlikKaydetAsync(
                    veterinerId, id, input, cancellationToken)
                : KayitSonucu.Yok(), cancellationToken);
    }

    public Task<KayitSonucu> MusaitlikSilAsync(int id,
        CancellationToken cancellationToken)
    {
        if (Admin) return yonetim.MusaitlikSilAsync(id, cancellationToken);
        if (!Hekim) return Task.FromResult(KayitSonucu.Yok());
        return YetkiliIslem.YazAsync(context, async () =>
            await context.VeterinerMusaitlikleri.AnyAsync(m => m.Id == id &&
                m.Veteriner.ApplicationUserId == kullanici.KullaniciId,
                cancellationToken)
                ? await yonetim.MusaitlikSilAsync(id, cancellationToken)
                : KayitSonucu.Yok(), cancellationToken);
    }

    public async Task<IReadOnlyList<Veteriner>> HizmetiSunanVeterinerleriGetirAsync(
        int hizmetId, CancellationToken cancellationToken)
    {
        if (!Admin && !Hekim) return [];
        var hekimler = await yonetim.HizmetiSunanVeterinerleriGetirAsync(
            hizmetId, cancellationToken);
        return Admin ? hekimler : hekimler.Where(v =>
            v.ApplicationUserId == kullanici.KullaniciId).ToList();
    }

    public async Task<VeterinerGunlukPlan?> GunlukPlanGetirAsync(int veterinerId,
        DateOnly tarih, int? hizmetId, CancellationToken cancellationToken)
    {
        if (Admin) return await yonetim.GunlukPlanGetirAsync(
            veterinerId, tarih, hizmetId, cancellationToken);
        if (!Hekim) return null;
        var klinikId = await context.Veterinerler.AsNoTracking()
            .Where(v => v.Id == veterinerId &&
                v.ApplicationUserId == kullanici.KullaniciId)
            .Select(v => (int?)v.KlinikId).SingleOrDefaultAsync(cancellationToken);
        if (klinikId is null) return null;
        if (hizmetId.HasValue && !await context.Hizmetler.AnyAsync(h =>
                h.Id == hizmetId.Value && h.KlinikId == klinikId.Value,
                cancellationToken)) return null;
        var plan = await yonetim.GunlukPlanGetirAsync(
            veterinerId, tarih, hizmetId, cancellationToken);
        // Çoklu okuma boyunca hesap bağı değişmişse sonucu dışarı vermeyiz.
        return await HekimBenimAsync(veterinerId, cancellationToken) ? plan : null;
    }

    private Task<bool> HekimBenimAsync(int id, CancellationToken token) =>
        context.Veterinerler.AnyAsync(v => v.Id == id &&
            v.ApplicationUserId == kullanici.KullaniciId, token);
}
