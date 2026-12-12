using Microsoft.EntityFrameworkCore;
using Vetsystem.Data;
using Vetsystem.Models;
using Vetsystem.Models.Entities;
using Vetsystem.Models.InputModels;
using Vetsystem.Security;

namespace Vetsystem.Services;

public sealed class KlinikHastaService(ApplicationDbContext db,
    IIstekKullanicisi kullanici, IKlinikTakvimi takvim,
    IAsiKaydiService asilar, IMuayeneKaydiService muayeneler)
    : IKlinikHastaService
{
    private readonly SaglikErisimi erisim = new(db, kullanici);

    public async Task<IReadOnlyList<KlinikHastaSatiri>> ListeleAsync(
        int? evcilHayvanId, CancellationToken cancellationToken)
    {
        var query = erisim.Hastalar();
        if (evcilHayvanId.HasValue)
            query = query.Where(h => h.EvcilHayvanId == evcilHayvanId.Value);
        return await Gorunum(query.OrderBy(h => h.EvcilHayvan.Ad)
                .ThenBy(h => h.EvcilHayvanId).ThenBy(h => h.KlinikId))
            .ToListAsync(cancellationToken);
    }

    public Task<KlinikHastaSatiri?> GetirAsync(int evcilHayvanId, int klinikId,
        CancellationToken cancellationToken) =>
        Gorunum(erisim.Hastalar().Where(h =>
            h.EvcilHayvanId == evcilHayvanId && h.KlinikId == klinikId))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<SaglikFormSecenekleri> BaglamaSecenekleriGetirAsync(
        CancellationToken cancellationToken)
    {
        if (!erisim.Admin) return new([], [], []);
        var animals = await db.EvcilHayvanlar.AsNoTracking()
            .OrderBy(h => h.Ad).ThenBy(h => h.Id)
            .Select(h => new SaglikHayvanSecenegi(h.Id,
                h.Ad + " — " + h.HayvanSahibi.Ad + " " + h.HayvanSahibi.Soyad))
            .ToListAsync(cancellationToken);
        var clinics = await db.Klinikler.AsNoTracking().OrderBy(k => k.Ad)
            .ThenBy(k => k.Id).Select(k => new SaglikKlinikSecenegi(k.Id, k.Ad))
            .ToListAsync(cancellationToken);
        return new(animals, clinics, []);
    }

    public Task<KayitSonucu> BaglaAsync(KlinikHastaInputModel input,
        CancellationToken cancellationToken)
    {
        if (!erisim.Admin) return Task.FromResult(KayitSonucu.Yok());
        return YetkiliIslem.YazAsync(db, async () =>
        {
            var errors = SaglikErisimi.Dogrula(input);
            if (errors.Count > 0) return KayitSonucu.Gecersiz(errors);
            if (!await db.EvcilHayvanlar.AnyAsync(
                    h => h.Id == input.EvcilHayvanId, cancellationToken) ||
                !await db.Klinikler.AnyAsync(
                    k => k.Id == input.KlinikId, cancellationToken))
                return KayitSonucu.Hata("Seçilen hayvan veya klinik bulunamadı.");
            if (await db.Set<KlinikHastaKaydi>().AnyAsync(h =>
                    h.EvcilHayvanId == input.EvcilHayvanId &&
                    h.KlinikId == input.KlinikId, cancellationToken))
                return KayitSonucu.Hata(
                    "Bu hayvanın seçilen klinikte zaten bir hasta dosyası var.");
            db.Set<KlinikHastaKaydi>().Add(new KlinikHastaKaydi
            {
                EvcilHayvanId = input.EvcilHayvanId,
                KlinikId = input.KlinikId,
                OlusturanKullaniciId = erisim.KullaniciId!,
                OlusturulmaZamani = takvim.UtcSimdi
            });
            await db.SaveChangesAsync(cancellationToken);
            return KayitSonucu.Tamam(input.EvcilHayvanId);
        }, cancellationToken);
    }

    public Task<KayitSonucu> AyirAsync(int evcilHayvanId, int klinikId,
        CancellationToken cancellationToken)
    {
        if (!erisim.Admin) return Task.FromResult(KayitSonucu.Yok());
        return YetkiliIslem.YazAsync(db, async () =>
        {
            var entity = await db.Set<KlinikHastaKaydi>()
                .SingleOrDefaultAsync(h => h.EvcilHayvanId == evcilHayvanId &&
                    h.KlinikId == klinikId, cancellationToken);
            if (entity is null) return KayitSonucu.Yok();
            if (await db.Set<AsiKaydi>().AnyAsync(a =>
                    a.EvcilHayvanId == evcilHayvanId &&
                    a.KlinikId == klinikId, cancellationToken) ||
                await db.Randevular.AnyAsync(r => r.EvcilHayvanId == evcilHayvanId &&
                    r.KlinikId == klinikId, cancellationToken) ||
                await db.Set<MuayeneKaydi>().AnyAsync(m =>
                    m.EvcilHayvanId == evcilHayvanId &&
                    m.KlinikId == klinikId, cancellationToken))
                return KayitSonucu.Hata(
                    "Sağlık geçmişi bulunan veya randevusu olan klinik bağlantısı ayrılamaz. " +
                    "Aşı, muayene ve randevu kayıtları korunur.");
            db.Remove(entity);
            await db.SaveChangesAsync(cancellationToken);
            return KayitSonucu.Tamam(evcilHayvanId);
        }, cancellationToken);
    }

    public async Task<HayvanSaglikOzeti?> HayvanOzetiGetirAsync(
        int evcilHayvanId, CancellationToken cancellationToken)
    {
        var query = db.EvcilHayvanlar.AsNoTracking()
            .Where(h => h.Id == evcilHayvanId);
        if (!erisim.Admin)
        {
            if (erisim.Hekim)
            {
                var patients = erisim.Hastalar();
                query = query.Where(h => patients.Any(p => p.EvcilHayvanId == h.Id));
            }
            else if (erisim.Uye)
                query = query.Where(h =>
                    h.HayvanSahibi.ApplicationUserId == erisim.KullaniciId);
            else return null;
        }
        var animal = await query.Select(h => new { h.Id, h.Ad, h.Tur })
            .SingleOrDefaultAsync(cancellationToken);
        if (animal is null) return null;
        return new(animal.Id, animal.Ad, animal.Tur,
            await ListeleAsync(animal.Id, cancellationToken),
            await asilar.ListeleAsync(animal.Id, true, false, cancellationToken),
            await muayeneler.ListeleAsync(animal.Id, null, true,
                cancellationToken));
    }

    private IQueryable<KlinikHastaSatiri> Gorunum(
        IQueryable<KlinikHastaKaydi> query)
    {
        var admin = erisim.Admin;
        return query.Select(h => new KlinikHastaSatiri(
            h.EvcilHayvanId, h.EvcilHayvan.Ad, h.KlinikId, h.Klinik.Ad,
            admin && !db.Set<AsiKaydi>().Any(a =>
                a.EvcilHayvanId == h.EvcilHayvanId && a.KlinikId == h.KlinikId) &&
            !db.Randevular.Any(r =>
                r.EvcilHayvanId == h.EvcilHayvanId && r.KlinikId == h.KlinikId) &&
            !db.Set<MuayeneKaydi>().Any(m =>
                m.EvcilHayvanId == h.EvcilHayvanId && m.KlinikId == h.KlinikId)));
    }
}
