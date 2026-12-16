using Microsoft.EntityFrameworkCore;
using Vetsystem.Models;
using Vetsystem.Models.Entities;

namespace Vetsystem.Services;

public sealed partial class RandevuService
{
    private sealed record RandevuPlani(Hizmet Hizmet,
        IReadOnlyList<RandevuCalismaAraligi> Araliklar);

    public async Task<RandevuMusaitlikGorunumu> UygunSaatlerAsync(
        int evcilHayvanId, int hizmetId, int veterinerId, DateOnly tarih,
        CancellationToken cancellationToken)
    {
        if (!erisim.RolVar)
            return new(tarih, [], [], "Bu işlem için giriş ve uygun rol gereklidir.");
        if (tarih == default || tarih < DateOnly.FromDateTime(YerelSimdi))
            return new(tarih, [], [], "Randevu tarihi geçmişte olamaz.");
        var (plan, error) = await PlanGetirAsync(evcilHayvanId, hizmetId,
            veterinerId, tarih, cancellationToken);
        if (error is not null)
            return new(tarih, [], [], error.Bulunamadi
                ? "Seçilen bilgiler için randevu oluşturma yetkiniz yok."
                : error.Hatalar.FirstOrDefault()?.ErrorMessage ??
                  "Seçilen bilgilerle uygun saat bulunamadı.");
        var busy = await DoluRandevular(veterinerId, tarih)
            .Select(r => new RandevuCalismaAraligi(
                r.BaslangicSaati, r.BitisSaati))
            .ToListAsync(cancellationToken);
        var now = YerelSimdi;
        var starts = new SortedSet<TimeOnly>();
        foreach (var interval in plan!.Araliklar)
        {
            // Tüm adaylar tam dakikadır; hizmet tek bir aralığa sığmalıdır.
            var firstMinute = (interval.BaslangicSaati.Ticks +
                TimeSpan.TicksPerMinute - 1) / TimeSpan.TicksPerMinute *
                TimeSpan.TicksPerMinute;
            for (var ticks = firstMinute;
                 ticks < interval.BitisSaati.Ticks;
                 ticks += TimeSpan.TicksPerMinute)
            {
                var start = new TimeOnly(ticks);
                if (!BitisiHesapla(start, plan.Hizmet.SureDakika, out var end) ||
                    end > interval.BitisSaati || tarih.ToDateTime(start) <= now)
                    continue;
                if (!busy.Any(r => start < r.BitisSaati &&
                                   r.BaslangicSaati < end))
                    starts.Add(start);
            }
        }
        return new(tarih, plan.Araliklar, starts.ToList(), starts.Count == 0
            ? "Seçilen gün ve hizmet süresi için uygun boş saat bulunamadı. " +
              "Başka bir tarih veya hekim seçebilirsiniz."
            : null);
    }

    private async Task<(RandevuPlani? Plan, KayitSonucu? Hata)> PlanGetirAsync(
        int evcilHayvanId, int hizmetId, int veterinerId, DateOnly tarih,
        CancellationToken cancellationToken)
    {
        if (!erisim.RolVar) return (null, KayitSonucu.Yok());
        var service = await db.Hizmetler.AsNoTracking().Include(h => h.Klinik)
            .SingleOrDefaultAsync(h => h.Id == hizmetId, cancellationToken);
        if (service is null)
            return (null, KayitSonucu.Hata(
                "Seçilen hizmet bulunamadı.", "HizmetId"));
        if (!await erisim.Hastalar().AnyAsync(h =>
                h.EvcilHayvanId == evcilHayvanId &&
                h.KlinikId == service.KlinikId, cancellationToken))
            return (null, KayitSonucu.Yok());
        if (!service.Klinik.Aktif)
            return (null, KayitSonucu.Hata(
                "Seçilen klinik randevu kabulüne kapalıdır.", "HizmetId"));
        if (!service.Aktif)
            return (null, KayitSonucu.Hata(
                "Seçilen hizmet aktif değildir.", "HizmetId"));
        var vet = await erisim.Hekimler().SingleOrDefaultAsync(v =>
            v.Id == veterinerId && v.KlinikId == service.KlinikId,
            cancellationToken);
        if (vet is null) return (null, KayitSonucu.Yok());
        if (!vet.Aktif)
            return (null, KayitSonucu.Hata(
                "Seçilen veteriner aktif değildir.", "VeterinerId"));
        if (!await db.VeterinerHizmetleri.AnyAsync(a =>
                a.VeterinerId == veterinerId && a.HizmetId == hizmetId &&
                a.KlinikId == service.KlinikId, cancellationToken))
            return (null, KayitSonucu.Hata(
                "Seçilen veteriner bu hizmeti sunmuyor.", "VeterinerId"));
        var day = await db.KlinikCalismaSaatleri.AsNoTracking()
            .SingleOrDefaultAsync(s => s.KlinikId == service.KlinikId &&
                s.Gun == tarih.DayOfWeek, cancellationToken);
        if (day is not { Kapali: false, AcilisSaati: not null,
                KapanisSaati: not null } ||
            day.KapanisSaati <= day.AcilisSaati)
            return (null, KayitSonucu.Hata(
                "Klinik seçilen gün kapalıdır.", "RandevuTarihi"));
        var opening = day.AcilisSaati.Value;
        var closing = day.KapanisSaati.Value;
        var intervals = await db.VeterinerMusaitlikleri.AsNoTracking()
            .Where(m => m.VeterinerId == veterinerId &&
                m.Gun == tarih.DayOfWeek)
            .OrderBy(m => m.BaslangicSaati)
            .Select(m => new RandevuCalismaAraligi(
                m.BaslangicSaati, m.BitisSaati))
            .ToListAsync(cancellationToken);
        var clipped = intervals.Select(m => new RandevuCalismaAraligi(
                m.BaslangicSaati < opening ? opening : m.BaslangicSaati,
                m.BitisSaati > closing ? closing : m.BitisSaati))
            .Where(m => m.BitisSaati > m.BaslangicSaati).ToList();
        if (clipped.Count == 0)
            return (null, KayitSonucu.Hata(
                "Seçilen veteriner bu gün için çalışmıyor.", "RandevuTarihi"));
        return (new(service, clipped), null);
    }

    private async Task<KayitSonucu?> SaatDogrulaAsync(RandevuPlani plan,
        int veterinerId, DateOnly date, TimeOnly start, int duration,
        int? haricRandevuId, CancellationToken cancellationToken)
    {
        if (start.Ticks % TimeSpan.TicksPerMinute != 0)
            return KayitSonucu.Hata(
                "Başlangıç saati tam dakika olmalıdır.", "BaslangicSaati");
        if (date == default || date.ToDateTime(start) <= YerelSimdi)
            return KayitSonucu.Hata(
                "Randevu başlangıcı gelecekte olmalıdır.", "RandevuTarihi");
        if (!BitisiHesapla(start, duration, out var end))
            return KayitSonucu.Hata(
                "Hizmet süresi geçerli olmalı ve aynı gün içinde bitmelidir.",
                "BaslangicSaati");
        if (!plan.Araliklar.Any(m => start >= m.BaslangicSaati &&
                                     end <= m.BitisSaati))
            return KayitSonucu.Hata(
                "Hizmetin tamamı kliniğin açık olduğu saatlerde, " +
                "veterinerin tek bir çalışma aralığına sığmalıdır.",
                "BaslangicSaati");
        var busy = DoluRandevular(veterinerId, date);
        if (haricRandevuId.HasValue)
            busy = busy.Where(r => r.Id != haricRandevuId.Value);
        // [başlangıç, bitiş): bitişte başlayan başka kayıt çakışmaz.
        if (await busy.AnyAsync(r => start < r.BitisSaati &&
                r.BaslangicSaati < end, cancellationToken))
            return KayitSonucu.Cakisma(
                "Bu saat aralığı başka bir randevu tarafından ayrılmış. " +
                "Lütfen uygun saatleri yenileyin.", "BaslangicSaati");
        return null;
    }

    private IQueryable<Randevu> DoluRandevular(int veterinerId, DateOnly date) =>
        db.Set<Randevu>().AsNoTracking().Where(r =>
            r.VeterinerId == veterinerId && r.RandevuTarihi == date &&
            (r.Durum == RandevuDurumu.OnayBekliyor ||
             r.Durum == RandevuDurumu.Onaylandi ||
             r.Durum == RandevuDurumu.Tamamlandi));

    private static bool BitisiHesapla(TimeOnly start, int duration,
        out TimeOnly end)
    {
        end = default;
        if (duration is < 1 or > 1440) return false;
        var ticks = start.Ticks + duration * TimeSpan.TicksPerMinute;
        // Gece yarısını saran TimeOnly.AddMinutes sonucuna izin vermeyiz.
        if (ticks >= TimeSpan.TicksPerDay) return false;
        end = new TimeOnly(ticks);
        return true;
    }
}
