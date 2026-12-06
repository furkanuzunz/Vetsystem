using Microsoft.EntityFrameworkCore;
using Vetsystem.Data;
using Vetsystem.Models;
using Vetsystem.Models.Entities;
using Vetsystem.Models.InputModels;
using Vetsystem.Security;

namespace Vetsystem.Services;

// HTTP, ileride API ve MCP aynı izinli arayüzü kullanır; kullanıcı ID'si formdan alınmaz.
public class YetkiliKlinikKayitService(ApplicationDbContext context,
    KlinikKayitService kayitlar, IIstekKullanicisi kullanici) : IKlinikKayitService
{
    private bool KimlikVar => kullanici.KimligiDogrulanmis &&
        !string.IsNullOrWhiteSpace(kullanici.KullaniciId);
    private bool Admin => KimlikVar && kullanici.RolundeMi(Roller.Admin);
    private bool Uye => KimlikVar && kullanici.RolundeMi(Roller.Uye);

    public async Task<IReadOnlyList<HayvanSahibiSatiri>> SahipleriListeleAsync(
        string? arama, CancellationToken cancellationToken)
    {
        if (Admin) return await kayitlar.SahipleriListeleAsync(arama, cancellationToken);
        if (!Uye) return [];
        var query = context.HayvanSahipleri.AsNoTracking()
            .Where(s => s.ApplicationUserId == kullanici.KullaniciId);
        if (!string.IsNullOrWhiteSpace(arama))
        {
            var metin = arama.Trim();
            query = query.Where(s => (s.Ad + " " + s.Soyad).Contains(metin) ||
                s.Telefon.Contains(metin));
        }
        return await query.OrderBy(s => s.Ad).ThenBy(s => s.Soyad)
            .ThenBy(s => s.Id).Select(s => new HayvanSahibiSatiri(
                s.Id, s.Ad, s.Soyad, s.Telefon, s.Eposta, s.EvcilHayvanlar.Count))
            .ToListAsync(cancellationToken);
    }

    public async Task<HayvanSahibi?> SahipGetirAsync(int id,
        CancellationToken cancellationToken)
    {
        if (Admin) return await kayitlar.SahipGetirAsync(id, cancellationToken);
        if (!Uye) return null;
        return await context.HayvanSahipleri.AsNoTracking()
            .Include(s => s.EvcilHayvanlar.OrderBy(h => h.Ad))
            .SingleOrDefaultAsync(s => s.Id == id &&
                s.ApplicationUserId == kullanici.KullaniciId, cancellationToken);
    }

    public async Task<IReadOnlyList<SahipSecenegi>> SahipSecenekleriAsync(
        CancellationToken cancellationToken)
    {
        if (Admin) return await kayitlar.SahipSecenekleriAsync(cancellationToken);
        if (!Uye) return [];
        return await context.HayvanSahipleri.AsNoTracking()
            .Where(s => s.ApplicationUserId == kullanici.KullaniciId)
            .OrderBy(s => s.Id)
            .Select(s => new SahipSecenegi(s.Id, s.Ad + " " + s.Soyad))
            .ToListAsync(cancellationToken);
    }

    public Task<KayitSonucu> SahipKaydetAsync(int? id,
        HayvanSahibiInputModel input, CancellationToken cancellationToken)
    {
        if (Admin) return kayitlar.SahipKaydetAsync(id, input, cancellationToken);
        if (!Uye) return Task.FromResult(KayitSonucu.Yok());
        return YetkiliIslem.YazAsync(context, async () =>
        {
            if (id.HasValue)
            {
                if (!await SahipBenimAsync(id.Value, cancellationToken))
                    return KayitSonucu.Yok();
                return await kayitlar.SahipKaydetAsync(id, input, cancellationToken);
            }
            if (await context.HayvanSahipleri.AnyAsync(s =>
                    s.ApplicationUserId == kullanici.KullaniciId, cancellationToken))
                return KayitSonucu.Hata(
                    "Hesabınıza bağlı bir sahip profili zaten var. " +
                    "Yeni profil yerine mevcut profilinizi düzenleyin.");
            var sonuc = await kayitlar.SahipKaydetAsync(null, input, cancellationToken);
            if (!sonuc.Basarili) return sonuc;
            var sahip = await context.HayvanSahipleri.SingleAsync(
                s => s.Id == sonuc.Id, cancellationToken);
            sahip.ApplicationUserId = kullanici.KullaniciId;
            await context.SaveChangesAsync(cancellationToken);
            return sonuc;
        }, cancellationToken);
    }

    public Task<KayitSonucu> SahipSilAsync(int id,
        CancellationToken cancellationToken)
    {
        if (Admin) return kayitlar.SahipSilAsync(id, cancellationToken);
        if (!Uye) return Task.FromResult(KayitSonucu.Yok());
        return YetkiliIslem.YazAsync(context, async () =>
            await SahipBenimAsync(id, cancellationToken)
                ? await kayitlar.SahipSilAsync(id, cancellationToken)
                : KayitSonucu.Yok(), cancellationToken);
    }

    public async Task<IReadOnlyList<EvcilHayvan>> HayvanlariListeleAsync(
        string? arama, CancellationToken cancellationToken)
    {
        if (Admin) return await kayitlar.HayvanlariListeleAsync(arama, cancellationToken);
        if (!Uye) return [];
        var query = context.EvcilHayvanlar.AsNoTracking().Include(h => h.HayvanSahibi)
            .Where(h => h.HayvanSahibi.ApplicationUserId == kullanici.KullaniciId);
        if (!string.IsNullOrWhiteSpace(arama))
        {
            var metin = arama.Trim();
            query = query.Where(h => h.Ad.Contains(metin) || h.Tur.Contains(metin) ||
                (h.HayvanSahibi.Ad + " " + h.HayvanSahibi.Soyad).Contains(metin));
        }
        return await query.OrderBy(h => h.Ad).ThenBy(h => h.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<EvcilHayvan?> HayvanGetirAsync(int id,
        CancellationToken cancellationToken)
    {
        if (Admin) return await kayitlar.HayvanGetirAsync(id, cancellationToken);
        if (!Uye) return null;
        return await context.EvcilHayvanlar.AsNoTracking().Include(h => h.HayvanSahibi)
            .SingleOrDefaultAsync(h => h.Id == id &&
                h.HayvanSahibi.ApplicationUserId == kullanici.KullaniciId,
                cancellationToken);
    }

    public Task<KayitSonucu> HayvanKaydetAsync(int? id,
        EvcilHayvanInputModel input, CancellationToken cancellationToken)
    {
        if (Admin) return kayitlar.HayvanKaydetAsync(id, input, cancellationToken);
        if (!Uye) return Task.FromResult(KayitSonucu.Yok());
        return YetkiliIslem.YazAsync(context, async () =>
        {
            if (id.HasValue && !await HayvanBenimAsync(id.Value, cancellationToken))
                return KayitSonucu.Yok();
            if (!await SahipBenimAsync(input.HayvanSahibiId, cancellationToken))
                return KayitSonucu.Yok();
            return await kayitlar.HayvanKaydetAsync(id, input, cancellationToken);
        }, cancellationToken);
    }

    public Task<KayitSonucu> HayvanSilAsync(int id,
        CancellationToken cancellationToken)
    {
        if (Admin) return kayitlar.HayvanSilAsync(id, cancellationToken);
        if (!Uye) return Task.FromResult(KayitSonucu.Yok());
        return YetkiliIslem.YazAsync(context, async () =>
            await HayvanBenimAsync(id, cancellationToken)
                ? await kayitlar.HayvanSilAsync(id, cancellationToken)
                : KayitSonucu.Yok(), cancellationToken);
    }

    private Task<bool> SahipBenimAsync(int id, CancellationToken token) =>
        context.HayvanSahipleri.AnyAsync(s => s.Id == id &&
            s.ApplicationUserId == kullanici.KullaniciId, token);
    private Task<bool> HayvanBenimAsync(int id, CancellationToken token) =>
        context.EvcilHayvanlar.AnyAsync(h => h.Id == id &&
            h.HayvanSahibi.ApplicationUserId == kullanici.KullaniciId, token);
}
