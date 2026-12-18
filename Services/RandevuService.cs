using Microsoft.EntityFrameworkCore;
using Vetsystem.Data;
using Vetsystem.Models;
using Vetsystem.Models.Entities;
using Vetsystem.Models.InputModels;
using Vetsystem.Security;

namespace Vetsystem.Services;

public sealed partial class RandevuService(ApplicationDbContext db,
    IIstekKullanicisi kullanici, IKlinikTakvimi takvim) : IRandevuService
{
    private readonly RandevuErisimi erisim = new(db, kullanici);
    private static readonly TimeZoneInfo Istanbul =
        TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");
    private DateTime YerelSimdi =>
        TimeZoneInfo.ConvertTime(takvim.UtcSimdi, Istanbul).DateTime;

    public async Task<IReadOnlyList<RandevuGorunumu>> ListeleAsync(
        DateOnly? tarih, int? veterinerId, RandevuDurumu? durum,
        CancellationToken cancellationToken)
    {
        var query = erisim.Randevular();
        if (tarih.HasValue) query = query.Where(r => r.RandevuTarihi == tarih);
        if (veterinerId.HasValue)
            query = query.Where(r => r.VeterinerId == veterinerId);
        if (durum.HasValue) query = query.Where(r => r.Durum == durum);
        return await Gorunum(query.OrderBy(r => r.RandevuTarihi)
                .ThenBy(r => r.BaslangicSaati).ThenBy(r => r.Id))
            .ToListAsync(cancellationToken);
    }

    public Task<RandevuGorunumu?> GetirAsync(int id,
        CancellationToken cancellationToken) =>
        Gorunum(erisim.Randevular().Where(r => r.Id == id))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<RandevuSecenekleri> SecenekleriGetirAsync(
        int? evcilHayvanId, int? hizmetId, CancellationToken cancellationToken)
    {
        var patients = erisim.Hastalar();
        var animals = await patients
            .Select(h => new { Id = h.EvcilHayvanId, h.EvcilHayvan.Ad })
            .Distinct().OrderBy(h => h.Ad).ThenBy(h => h.Id)
            .Select(h => new SaglikHayvanSecenegi(h.Id, h.Ad))
            .ToListAsync(cancellationToken);
        if (evcilHayvanId.HasValue)
            patients = patients.Where(h => h.EvcilHayvanId == evcilHayvanId);
        var vets = erisim.Hekimler().Where(v => v.Aktif && v.Klinik.Aktif);
        var services = db.Hizmetler.AsNoTracking().Where(h =>
            h.Aktif && h.Klinik.Aktif &&
            patients.Any(p => p.KlinikId == h.KlinikId) &&
            vets.Any(v => v.Hizmetler.Any(a => a.HizmetId == h.Id)));
        var serviceOptions = await services.OrderBy(h => h.Klinik.Ad)
            .ThenBy(h => h.Ad).ThenBy(h => h.Id)
            .Select(h => new RandevuHizmetSecenegi(h.Id, h.KlinikId,
                h.Ad, h.Klinik.Ad, h.SureDakika, h.Ucret))
            .ToListAsync(cancellationToken);
        var eligibleServices = hizmetId.HasValue
            ? services.Where(h => h.Id == hizmetId) : services;
        var vetOptions = await vets.Where(v => v.Hizmetler.Any(a =>
                eligibleServices.Any(h => h.Id == a.HizmetId &&
                    h.KlinikId == v.KlinikId)))
            .OrderBy(v => v.Ad).ThenBy(v => v.Soyad).ThenBy(v => v.Id)
            .Select(v => new RandevuVeterinerSecenegi(
                v.Id, v.KlinikId, v.Ad + " " + v.Soyad))
            .ToListAsync(cancellationToken);
        return new(animals, serviceOptions, vetOptions);
    }

    public Task<KayitSonucu> OlusturAsync(RandevuInputModel input,
        CancellationToken cancellationToken)
    {
        // Talebi Üye veya Admin oluşturur; hekim mevcut talepleri yönetir.
        if (!erisim.Admin && !erisim.Uye)
            return Task.FromResult(KayitSonucu.Yok());
        // SQLite immediate yazma işlemi tüm kimlik ve uygunluk okumalarından önce açılır.
        return YetkiliIslem.YazAsync(db, async () =>
        {
            var errors = SaglikErisimi.Dogrula(input);
            if (errors.Count > 0) return KayitSonucu.Gecersiz(errors);
            if (input.RandevuTarihi is null || input.BaslangicSaati is null ||
                input.RandevuTarihi == default(DateOnly))
                return KayitSonucu.Hata("Geçerli bir tarih ve başlangıç saati seçiniz.");
            var (plan, error) = await PlanGetirAsync(input.EvcilHayvanId,
                input.HizmetId, input.VeterinerId, input.RandevuTarihi.Value,
                cancellationToken);
            if (error is not null) return error;
            var date = input.RandevuTarihi.Value;
            var start = input.BaslangicSaati.Value;
            var duration = plan!.Hizmet.SureDakika;
            var suitability = await SaatDogrulaAsync(plan, input.VeterinerId,
                date, start, duration, null, cancellationToken);
            if (suitability is not null) return suitability;
            BitisiHesapla(start, duration, out var end);
            var entity = new Randevu
            {
                KlinikId = plan.Hizmet.KlinikId,
                EvcilHayvanId = input.EvcilHayvanId,
                VeterinerId = input.VeterinerId,
                HizmetId = input.HizmetId,
                RandevuTarihi = date,
                BaslangicSaati = start,
                BitisSaati = end,
                HizmetSuresiDakika = duration,
                HizmetUcreti = plan.Hizmet.Ucret,
                Durum = RandevuDurumu.OnayBekliyor,
                OlusturanKullaniciId = erisim.KullaniciId!,
                OlusturulmaZamani = takvim.UtcSimdi,
                Aciklama = SaglikErisimi.BosIseNull(input.Aciklama)
            };
            db.Set<Randevu>().Add(entity);
            await db.SaveChangesAsync(cancellationToken);
            return KayitSonucu.Tamam(entity.Id);
        }, cancellationToken, cakismaOlarakIsle: true);
    }

    private IQueryable<RandevuGorunumu> Gorunum(IQueryable<Randevu> query)
    {
        var staff = erisim.Admin || erisim.Hekim;
        var now = YerelSimdi;
        var today = DateOnly.FromDateTime(now);
        var time = TimeOnly.FromDateTime(now);
        return query.Select(r => new RandevuGorunumu
        {
            Id = r.Id,
            KlinikId = r.KlinikId,
            KlinikAdi = r.KlinikHastaKaydi.Klinik.Ad,
            EvcilHayvanId = r.EvcilHayvanId,
            HayvanAdi = r.KlinikHastaKaydi.EvcilHayvan.Ad,
            VeterinerId = r.VeterinerId,
            VeterinerAdi = r.Veteriner.Ad + " " + r.Veteriner.Soyad,
            HizmetId = r.HizmetId,
            HizmetAdi = r.Hizmet.Ad,
            RandevuTarihi = r.RandevuTarihi,
            BaslangicSaati = r.BaslangicSaati,
            BitisSaati = r.BitisSaati,
            HizmetSuresiDakika = r.HizmetSuresiDakika,
            HizmetUcreti = r.HizmetUcreti,
            Durum = r.Durum,
            OlusturulmaZamani = r.OlusturulmaZamani,
            Aciklama = r.Aciklama,
            OnayRedZamani = r.OnayRedZamani,
            IslemNotu = r.IslemNotu,
            MuayeneKaydiId = r.MuayeneKaydi == null ? null : r.MuayeneKaydi.Id,
            KayitSurumu = RandevuSurumu.Hesapla(r,
                r.MuayeneKaydi == null ? null : r.MuayeneKaydi.Id),
            Duzenlenebilir = r.Durum == RandevuDurumu.OnayBekliyor &&
                r.MuayeneKaydi == null && (r.RandevuTarihi > today ||
                    r.RandevuTarihi == today && r.BaslangicSaati > time),
            Silinebilir = erisim.Admin && r.MuayeneKaydi == null &&
                (r.Durum == RandevuDurumu.Reddedildi ||
                 r.Durum == RandevuDurumu.IptalEdildi),
            OnaySuresiGecmis = r.Durum == RandevuDurumu.OnayBekliyor &&
                (r.RandevuTarihi < today ||
                 r.RandevuTarihi == today && r.BaslangicSaati <= time),
            Onaylanabilir = staff && r.Durum == RandevuDurumu.OnayBekliyor &&
                (r.RandevuTarihi > today ||
                 r.RandevuTarihi == today && r.BaslangicSaati > time),
            Reddedilebilir = staff && r.Durum == RandevuDurumu.OnayBekliyor,
            IptalEdilebilir =
                (r.Durum == RandevuDurumu.OnayBekliyor ||
                 r.Durum == RandevuDurumu.Onaylandi) &&
                (r.RandevuTarihi > today ||
                 r.RandevuTarihi == today && r.BaslangicSaati > time),
            Tamamlanabilir = staff && r.Durum == RandevuDurumu.Onaylandi &&
                (r.RandevuTarihi < today ||
                 r.RandevuTarihi == today && r.BitisSaati <= time),
            MuayeneEklenebilir = staff && r.Durum == RandevuDurumu.Tamamlandi &&
                r.MuayeneKaydi == null
        });
    }
}
