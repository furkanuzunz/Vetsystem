using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using Vetsystem.Data;
using Vetsystem.Models;
using Vetsystem.Models.Entities;
using Vetsystem.Models.InputModels;
using Vetsystem.Security;

namespace Vetsystem.Services;

public sealed class AsiKaydiService(ApplicationDbContext db,
    IIstekKullanicisi kullanici, IKlinikTakvimi takvim) : IAsiKaydiService
{
    private readonly SaglikErisimi erisim = new(db, kullanici);

    public async Task<IReadOnlyList<AsiKaydiGorunumu>> ListeleAsync(
        int? evcilHayvanId, bool eskiTarihten, bool yaklasanlar,
        CancellationToken cancellationToken)
    {
        var query = erisim.Asilar();
        if (evcilHayvanId.HasValue)
            query = query.Where(a => a.EvcilHayvanId == evcilHayvanId.Value);
        if (yaklasanlar)
        {
            var today = takvim.Bugun;
            var limit = today.AddDays(30);
            query = query.Where(a => a.SonrakiDozTarihi >= today &&
                a.SonrakiDozTarihi <= limit);
        }
        query = eskiTarihten
            ? query.OrderBy(a => a.UygulamaTarihi).ThenBy(a => a.Id)
            : query.OrderByDescending(a => a.UygulamaTarihi)
                .ThenByDescending(a => a.Id);
        return await Gorunum(query).ToListAsync(cancellationToken);
    }

    public Task<AsiKaydiGorunumu?> GetirAsync(int id,
        CancellationToken cancellationToken) =>
        Gorunum(erisim.Asilar().Where(a => a.Id == id))
            .SingleOrDefaultAsync(cancellationToken);

    public Task<SaglikFormSecenekleri> SecenekleriGetirAsync(
        CancellationToken cancellationToken) =>
        erisim.SeceneklerAsync(cancellationToken);

    public Task<KayitSonucu> KaydetAsync(int? id, AsiKaydiInputModel input,
        CancellationToken cancellationToken)
    {
        if (!erisim.YazmaRolu) return Task.FromResult(KayitSonucu.Yok());
        return YetkiliIslem.YazAsync(db, async () =>
        {
            AsiKaydi? entity = null;
            if (id.HasValue)
            {
                entity = await erisim.Asilar().AsTracking()
                    .SingleOrDefaultAsync(a => a.Id == id.Value,
                        cancellationToken);
                if (entity is null || !erisim.Admin &&
                    entity.OlusturanKullaniciId != erisim.KullaniciId)
                    return KayitSonucu.Yok();
                if (entity.EvcilHayvanId != input.EvcilHayvanId ||
                    entity.KlinikId != input.KlinikId)
                    return KayitSonucu.Hata(
                        "Kaydın hayvanı ve kliniği değiştirilemez.");
            }
            if (!await erisim.HastaIzinliAsync(input.EvcilHayvanId,
                    input.KlinikId, cancellationToken))
                return KayitSonucu.Yok();
            var errors = SaglikErisimi.Dogrula(input);
            if (input.UygulamaTarihi == default(DateOnly) ||
                input.UygulamaTarihi > takvim.Bugun)
                errors.Add(new ValidationResult(
                    "Uygulama tarihi geçerli olmalı ve gelecekte olmamalıdır.",
                    [nameof(input.UygulamaTarihi)]));
            if (errors.Count > 0) return KayitSonucu.Gecersiz(errors);

            if (entity is null)
            {
                entity = new AsiKaydi
                {
                    EvcilHayvanId = input.EvcilHayvanId,
                    KlinikId = input.KlinikId,
                    OlusturanKullaniciId = erisim.KullaniciId!,
                    OlusturulmaZamani = takvim.UtcSimdi
                };
                db.Set<AsiKaydi>().Add(entity);
            }
            entity.AsiAdi = input.AsiAdi.Trim();
            entity.UygulamaTarihi = input.UygulamaTarihi!.Value;
            entity.SonrakiDozTarihi = input.SonrakiDozTarihi;
            entity.Aciklama = SaglikErisimi.BosIseNull(input.Aciklama);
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
            var entity = await db.Set<AsiKaydi>().SingleOrDefaultAsync(
                a => a.Id == id, cancellationToken);
            if (entity is null) return KayitSonucu.Yok();
            db.Remove(entity);
            await db.SaveChangesAsync(cancellationToken);
            return KayitSonucu.Tamam(id);
        }, cancellationToken);
    }

    private IQueryable<AsiKaydiGorunumu> Gorunum(IQueryable<AsiKaydi> query)
    {
        var admin = erisim.Admin;
        var hekim = erisim.Hekim;
        var userId = erisim.KullaniciId;
        var today = takvim.Bugun;
        var limit = today.AddDays(30);
        return query.Select(a => new AsiKaydiGorunumu(
            a.Id, a.EvcilHayvanId, a.EvcilHayvan.Ad,
            a.KlinikId, a.KlinikHastaKaydi.Klinik.Ad, a.AsiAdi,
            a.UygulamaTarihi, a.SonrakiDozTarihi, a.Aciklama,
            admin || hekim ? db.Users.Where(u =>
                u.Id == a.OlusturanKullaniciId)
                .Select(u => u.UserName).FirstOrDefault() ?? "Yetkili kullanıcı"
                : "Yetkili kullanıcı",
            admin || hekim && a.OlusturanKullaniciId == userId,
            admin,
            a.SonrakiDozTarihi >= today && a.SonrakiDozTarihi <= limit));
    }
}
