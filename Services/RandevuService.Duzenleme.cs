using Microsoft.EntityFrameworkCore;
using Vetsystem.Models.Entities;
using Vetsystem.Models.InputModels;

namespace Vetsystem.Services;

public sealed partial class RandevuService
{
    public Task<KayitSonucu> DuzenleAsync(int id, RandevuDuzenleInputModel input,
        CancellationToken cancellationToken)
    {
        if (!erisim.RolVar) return Task.FromResult(KayitSonucu.Yok());
        return YetkiliIslem.YazAsync(db, async () =>
        {
            var row = await erisim.Randevular().Include(r => r.MuayeneKaydi)
                .SingleOrDefaultAsync(r => r.Id == id, cancellationToken);
            if (row is null) return KayitSonucu.Yok();
            var errors = SaglikErisimi.Dogrula(input);
            if (errors.Count != 0) return KayitSonucu.Gecersiz(errors);
            if (!SurumAyni(row, input.KayitSurumu)) return EskiForm();
            if (row.Durum != RandevuDurumu.OnayBekliyor || row.MuayeneKaydi is not null ||
                row.RandevuTarihi.ToDateTime(row.BaslangicSaati) <= YerelSimdi)
                return KayitSonucu.Cakisma(
                    "Yalnız gelecekteki, onay bekleyen ve muayeneye bağlı olmayan randevu düzenlenebilir.");
            if (input.RandevuTarihi is null || input.BaslangicSaati is null)
                return KayitSonucu.Hata("Tarih ve başlangıç saati gereklidir.");
            var (plan, error) = await PlanGetirAsync(input.EvcilHayvanId, input.HizmetId,
                input.VeterinerId, input.RandevuTarihi.Value, cancellationToken);
            if (error is not null) return error;
            var degisti = row.EvcilHayvanId != input.EvcilHayvanId ||
                row.HizmetId != input.HizmetId || row.VeterinerId != input.VeterinerId ||
                row.RandevuTarihi != input.RandevuTarihi ||
                row.BaslangicSaati != input.BaslangicSaati;
            // Rezervasyon değişirse güncel fiyat/süre; yalnız açıklamada eski snapshot.
            var duration = degisti ? plan!.Hizmet.SureDakika : row.HizmetSuresiDakika;
            var price = degisti ? plan!.Hizmet.Ucret : row.HizmetUcreti;
            var date = input.RandevuTarihi.Value;
            var start = input.BaslangicSaati.Value;
            var uygunluk = await SaatDogrulaAsync(plan!, input.VeterinerId, date,
                start, duration, id, cancellationToken);
            if (uygunluk is not null) return uygunluk;
            BitisiHesapla(start, duration, out var end);
            var note = SaglikErisimi.BosIseNull(input.Aciklama);
            var utc = takvim.UtcSimdi;
            if (row.SonIslemZamani.HasValue && utc <= row.SonIslemZamani.Value)
                utc = row.SonIslemZamani.Value.AddTicks(1);
            // İlişki anahtarlarını taşıyan satır EF'de anahtar değiştirilerek izlenmez.
            // UPDATE aynı yetkili immediate transaction içinde, trigger/FK korumasıyla yapılır.
            var count = await db.Randevular.Where(r => r.Id == id &&
                    r.Durum == RandevuDurumu.OnayBekliyor).ExecuteUpdateAsync(set => set
                .SetProperty(r => r.KlinikId, plan!.Hizmet.KlinikId)
                .SetProperty(r => r.EvcilHayvanId, input.EvcilHayvanId)
                .SetProperty(r => r.HizmetId, input.HizmetId)
                .SetProperty(r => r.VeterinerId, input.VeterinerId)
                .SetProperty(r => r.RandevuTarihi, date)
                .SetProperty(r => r.BaslangicSaati, start)
                .SetProperty(r => r.BitisSaati, end)
                .SetProperty(r => r.HizmetSuresiDakika, duration)
                .SetProperty(r => r.HizmetUcreti, price)
                .SetProperty(r => r.Aciklama, note)
                .SetProperty(r => r.SonIslemKullaniciId, erisim.KullaniciId)
                .SetProperty(r => r.SonIslemZamani, utc), cancellationToken);
            return count == 1 ? KayitSonucu.Tamam(id) : EskiForm();
        }, cancellationToken, cakismaOlarakIsle: true);
    }

    public Task<KayitSonucu> SilAsync(int id, string kayitSurumu,
        CancellationToken cancellationToken)
    {
        if (!erisim.Admin) return Task.FromResult(KayitSonucu.Yok());
        return YetkiliIslem.YazAsync(db, async () =>
        {
            var row = await erisim.Randevular().Include(r => r.MuayeneKaydi)
                .SingleOrDefaultAsync(r => r.Id == id, cancellationToken);
            if (row is null) return KayitSonucu.Yok();
            if (!SurumAyni(row, kayitSurumu)) return EskiForm();
            if (row.MuayeneKaydi is not null || row.Durum is not
                (RandevuDurumu.IptalEdildi or RandevuDurumu.Reddedildi))
                return KayitSonucu.Cakisma(
                    "Yalnız iptal edilmiş veya reddedilmiş, muayeneye bağlı olmayan randevu silinebilir.");
            var count = await db.Randevular.Where(r => r.Id == id &&
                (r.Durum == RandevuDurumu.IptalEdildi || r.Durum == RandevuDurumu.Reddedildi))
                .ExecuteDeleteAsync(cancellationToken);
            return count == 1 ? KayitSonucu.Tamam() : EskiForm();
        }, cancellationToken, cakismaOlarakIsle: true);
    }

    private static bool SurumAyni(Randevu row, string? revision) =>
        !string.IsNullOrEmpty(revision) && string.Equals(revision,
            RandevuSurumu.Hesapla(row, row.MuayeneKaydi?.Id), StringComparison.Ordinal);

    private static KayitSonucu EskiForm() => KayitSonucu.Cakisma(
        "Kayıt başka bir işlemde değişti. Sayfayı yeniden açıp güncel bilgilerle deneyiniz.");
}
