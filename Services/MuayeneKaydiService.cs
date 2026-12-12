using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Vetsystem.Data;
using Vetsystem.Models;
using Vetsystem.Models.Entities;
using Vetsystem.Models.InputModels;
using Vetsystem.Security;

namespace Vetsystem.Services;

public sealed class MuayeneKaydiService(ApplicationDbContext db,
    IIstekKullanicisi kullanici, IKlinikTakvimi takvim) : IMuayeneKaydiService
{
    private readonly SaglikErisimi erisim = new(db, kullanici);

    public async Task<IReadOnlyList<MuayeneKaydiGorunumu>> ListeleAsync(
        int? evcilHayvanId, int? veterinerId, bool eskiTarihten,
        CancellationToken cancellationToken)
    {
        var query = erisim.Muayeneler();
        if (evcilHayvanId.HasValue)
            query = query.Where(m => m.EvcilHayvanId == evcilHayvanId.Value);
        if (veterinerId.HasValue)
            query = query.Where(m => m.VeterinerId == veterinerId.Value);
        query = eskiTarihten
            ? query.OrderBy(m => m.MuayeneTarihi).ThenBy(m => m.Id)
            : query.OrderByDescending(m => m.MuayeneTarihi)
                .ThenByDescending(m => m.Id);
        return await Gorunum(query).ToListAsync(cancellationToken);
    }

    public Task<MuayeneKaydiGorunumu?> GetirAsync(int id,
        CancellationToken cancellationToken) =>
        Gorunum(erisim.Muayeneler().Where(m => m.Id == id))
            .SingleOrDefaultAsync(cancellationToken);

    public Task<SaglikFormSecenekleri> SecenekleriGetirAsync(
        CancellationToken cancellationToken) =>
        erisim.SeceneklerAsync(cancellationToken);

    public Task<KayitSonucu> KaydetAsync(int? id, MuayeneKaydiInputModel input,
        CancellationToken cancellationToken)
    {
        if (!erisim.YazmaRolu) return Task.FromResult(KayitSonucu.Yok());
        return YetkiliIslem.YazAsync(db, async () =>
        {
            MuayeneKaydi? entity = null;
            if (id.HasValue)
            {
                entity = await erisim.Muayeneler().AsTracking().SingleOrDefaultAsync(
                    m => m.Id == id.Value, cancellationToken);
                if (entity is null || !erisim.Admin &&
                    (entity.OlusturanKullaniciId != erisim.KullaniciId ||
                     !await erisim.KendiHekimiAsync(entity.VeterinerId,
                         entity.KlinikId, cancellationToken)))
                    return KayitSonucu.Yok();
                if (entity.EvcilHayvanId != input.EvcilHayvanId ||
                    entity.KlinikId != input.KlinikId)
                    return KayitSonucu.Hata(
                        "Kaydın hayvanı ve kliniği değiştirilemez.");
                if (entity.RandevuId.HasValue &&
                    (entity.VeterinerId != input.VeterinerId ||
                     entity.MuayeneTarihi != input.MuayeneTarihi))
                    return KayitSonucu.Hata(
                        "Randevuya bağlı kaydın hekimi ve tarihi değiştirilemez.");
            }
            if (!await erisim.HastaIzinliAsync(input.EvcilHayvanId,
                    input.KlinikId, cancellationToken))
                return KayitSonucu.Yok();
            if (!erisim.Admin && !await erisim.KendiHekimiAsync(
                    input.VeterinerId, input.KlinikId, cancellationToken))
                return KayitSonucu.Yok();
            var errors = SaglikErisimi.Dogrula(input);
            if (input.MuayeneTarihi == default(DateOnly) ||
                input.MuayeneTarihi > takvim.Bugun)
                errors.Add(new ValidationResult(
                    "Muayene tarihi geçerli olmalı ve gelecekte olmamalıdır.",
                    [nameof(input.MuayeneTarihi)]));
            if (!await db.Veterinerler.AnyAsync(v =>
                    v.Id == input.VeterinerId &&
                    v.KlinikId == input.KlinikId, cancellationToken))
                errors.Add(new ValidationResult(
                    "Muayene için seçilen hekim bu kliniğe bağlı olmalıdır.",
                    [nameof(input.VeterinerId)]));
            if (errors.Count > 0) return KayitSonucu.Gecersiz(errors);

            if (entity is null)
            {
                entity = new MuayeneKaydi
                {
                    EvcilHayvanId = input.EvcilHayvanId,
                    KlinikId = input.KlinikId,
                    Kaynak = MuayeneKaynakTuru.GecmisKayit,
                    OlusturanKullaniciId = erisim.KullaniciId!,
                    OlusturulmaZamani = takvim.UtcSimdi
                };
                db.Set<MuayeneKaydi>().Add(entity);
            }
            entity.VeterinerId = input.VeterinerId;
            entity.MuayeneTarihi = input.MuayeneTarihi!.Value;
            entity.Sikayet = input.Sikayet.Trim();
            entity.KlinikGozlem = SaglikErisimi.BosIseNull(input.KlinikGozlem);
            entity.TaniNotu = SaglikErisimi.BosIseNull(input.TaniNotu);
            entity.TedaviOneriNotu =
                SaglikErisimi.BosIseNull(input.TedaviOneriNotu);
            await db.SaveChangesAsync(cancellationToken);
            return KayitSonucu.Tamam(entity.Id);
        }, cancellationToken);
    }

    public Task<KayitSonucu> SilAsync(int id,
        CancellationToken cancellationToken)
    {
        if (!erisim.Admin) return Task.FromResult(KayitSonucu.Yok());
        return YetkiliIslem.YazAsync(db, async () =>
        {
            var entity = await db.Set<MuayeneKaydi>().SingleOrDefaultAsync(
                m => m.Id == id, cancellationToken);
            if (entity is null) return KayitSonucu.Yok();
            db.Remove(entity);
            await db.SaveChangesAsync(cancellationToken);
            return KayitSonucu.Tamam(id);
        }, cancellationToken);
    }

    public Task<KayitSonucu> RandevudanKaydetAsync(int randevuId,
        RandevuMuayeneInputModel input, CancellationToken cancellationToken)
    {
        if (!erisim.YazmaRolu) return Task.FromResult(KayitSonucu.Yok());
        return YetkiliIslem.YazAsync(db, async () =>
        {
            var randevu = await db.Randevular.AsNoTracking()
                .SingleOrDefaultAsync(r => r.Id == randevuId, cancellationToken);
            if (randevu is null || !erisim.Admin &&
                !await erisim.KendiHekimiAsync(randevu.VeterinerId,
                    randevu.KlinikId, cancellationToken)) return KayitSonucu.Yok();
            if (randevu.Durum != RandevuDurumu.Tamamlandi)
                return KayitSonucu.Hata(
                    "Muayene notu yalnız tamamlanan randevuya eklenebilir.");
            if (await db.MuayeneKayitlari.AnyAsync(
                    m => m.RandevuId == randevuId, cancellationToken))
                return KayitSonucu.Hata("Bu randevunun muayene notu zaten var.");
            var errors = SaglikErisimi.Dogrula(input);
            if (errors.Count > 0) return KayitSonucu.Gecersiz(errors);
            var entity = new MuayeneKaydi
            {
                RandevuId = randevu.Id,
                EvcilHayvanId = randevu.EvcilHayvanId,
                KlinikId = randevu.KlinikId,
                VeterinerId = randevu.VeterinerId,
                MuayeneTarihi = randevu.RandevuTarihi,
                Kaynak = MuayeneKaynakTuru.Randevu,
                Sikayet = input.Sikayet.Trim(),
                KlinikGozlem = SaglikErisimi.BosIseNull(input.KlinikGozlem),
                TaniNotu = SaglikErisimi.BosIseNull(input.TaniNotu),
                TedaviOneriNotu = SaglikErisimi.BosIseNull(input.TedaviOneriNotu),
                OlusturanKullaniciId = erisim.KullaniciId!,
                OlusturulmaZamani = takvim.UtcSimdi
            };
            db.MuayeneKayitlari.Add(entity);
            await db.SaveChangesAsync(cancellationToken);
            return KayitSonucu.Tamam(entity.Id);
        }, cancellationToken);
    }

    private IQueryable<MuayeneKaydiGorunumu> Gorunum(
        IQueryable<MuayeneKaydi> query)
    {
        var admin = erisim.Admin;
        var hekim = erisim.Hekim;
        var userId = erisim.KullaniciId;
        return query.Select(m => new MuayeneKaydiGorunumu(
            m.Id, m.EvcilHayvanId, m.EvcilHayvan.Ad,
            m.KlinikId, m.KlinikHastaKaydi.Klinik.Ad,
            m.VeterinerId, m.Veteriner.Ad + " " + m.Veteriner.Soyad,
            m.MuayeneTarihi, m.Sikayet, m.KlinikGozlem, m.TaniNotu,
            m.TedaviOneriNotu, m.Kaynak,
            admin || hekim ? db.Users.Where(u =>
                u.Id == m.OlusturanKullaniciId)
                .Select(u => u.UserName).FirstOrDefault() ?? "Yetkili kullanıcı"
                : "Yetkili kullanıcı",
            admin || hekim && m.OlusturanKullaniciId == userId &&
                db.Veterinerler.Any(v => v.Id == m.VeterinerId && v.Aktif &&
                    v.ApplicationUserId == userId && v.KlinikId == m.KlinikId),
            admin, m.RandevuId));
    }
}
