using Microsoft.EntityFrameworkCore;
using Vetsystem.Models.Entities;

namespace Vetsystem.Services;

public sealed partial class RandevuService
{
    public Task<KayitSonucu> DurumDegistirAsync(int id, RandevuDurumu hedef,
        string? islemNotu, CancellationToken cancellationToken)
    {
        if (!erisim.RolVar) return Task.FromResult(KayitSonucu.Yok());
        if (!erisim.Admin && !erisim.Hekim && hedef != RandevuDurumu.IptalEdildi)
            return Task.FromResult(KayitSonucu.Yok());
        return YetkiliIslem.YazAsync(db, async () =>
        {
            var entity = await erisim.Randevular().AsTracking()
                .SingleOrDefaultAsync(r => r.Id == id, cancellationToken);
            if (entity is null) return KayitSonucu.Yok();
            // Önceki çağrıda izlenmiş entity varsa transaction içindeki güncel
            // durumu okuruz. Durum ayrıca EF concurrency token olarak korunur.
            await db.Entry(entity).ReloadAsync(cancellationToken);
            var note = SaglikErisimi.BosIseNull(islemNotu);
            if (note?.Length > 1000)
                return KayitSonucu.Hata(
                    "İşlem notu en fazla 1000 karakter olabilir.", "IslemNotu");
            var now = YerelSimdi;
            var future = entity.RandevuTarihi
                .ToDateTime(entity.BaslangicSaati) > now;
            var pending = entity.Durum == RandevuDurumu.OnayBekliyor;
            var approved = entity.Durum == RandevuDurumu.Onaylandi;
            var staff = erisim.Admin || erisim.Hekim;
            var allowed = hedef switch
            {
                RandevuDurumu.Onaylandi => staff && pending && future,
                RandevuDurumu.Reddedildi => staff && pending,
                RandevuDurumu.IptalEdildi => (pending || approved) && future,
                RandevuDurumu.Tamamlandi => staff && approved &&
                    entity.RandevuTarihi.ToDateTime(entity.BitisSaati) <= now,
                _ => false
            };
            if (!allowed)
                return KayitSonucu.Cakisma(
                    "Randevunun mevcut durumu veya saati bu işleme uygun değil.");

            if (hedef == RandevuDurumu.Onaylandi)
            {
                // Hizmetin güncel fiyatı/süresi yerine rezervasyonda saklanan
                // süreyi doğrularız; geçmiş fiyat ve süre değiştirilmez.
                var (plan, error) = await PlanGetirAsync(entity.EvcilHayvanId,
                    entity.HizmetId, entity.VeterinerId, entity.RandevuTarihi,
                    cancellationToken);
                if (error is not null) return error;
                var suitability = await SaatDogrulaAsync(plan!,
                    entity.VeterinerId, entity.RandevuTarihi,
                    entity.BaslangicSaati, entity.HizmetSuresiDakika,
                    entity.Id, cancellationToken);
                if (suitability is not null) return suitability;
            }

            var utc = takvim.UtcSimdi;
            if (hedef is RandevuDurumu.Onaylandi or RandevuDurumu.Reddedildi)
            {
                entity.OnayRedKullaniciId = erisim.KullaniciId;
                entity.OnayRedZamani = utc;
            }
            entity.Durum = hedef;
            entity.SonIslemKullaniciId = erisim.KullaniciId;
            entity.SonIslemZamani = utc;
            entity.IslemNotu = note;
            await db.SaveChangesAsync(cancellationToken);
            return KayitSonucu.Tamam(entity.Id);
        }, cancellationToken, cakismaOlarakIsle: true);
    }
}
