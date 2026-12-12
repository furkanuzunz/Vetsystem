using System.ComponentModel.DataAnnotations;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Vetsystem.Data;
using Vetsystem.Models;
using Vetsystem.Models.Entities;
using Vetsystem.Models.InputModels;

namespace Vetsystem.Services;

public class KlinikYonetimService(ApplicationDbContext context)
    : IKlinikYonetimService
{
    public Task<Klinik?> KlinikGetirAsync(CancellationToken cancellationToken) =>
        context.Klinikler.AsNoTracking().Include(k => k.CalismaSaatleri)
            .OrderBy(k => k.Id).FirstOrDefaultAsync(cancellationToken);

    public async Task<KayitSonucu> KlinikKaydetAsync(KlinikInputModel input,
        CancellationToken cancellationToken)
    {
        var hatalar = Dogrula(input);
        if (hatalar.Count > 0) return KayitSonucu.Gecersiz(hatalar);
        // İlk kurulumdaki iki isteğin iki ayrı klinik üretmesini engeller.
        await using var transaction =
            await context.Database.BeginTransactionAsync(cancellationToken);
        var klinik = await context.Klinikler.OrderBy(k => k.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (klinik is null)
        {
            klinik = new Klinik();
            foreach (var gun in HaftaGunleri.Sira)
                klinik.CalismaSaatleri.Add(new KlinikCalismaSaati
                    { Gun = gun, Kapali = true });
            context.Klinikler.Add(klinik);
        }
        if (!input.Aktif && await RandevuPlanKoruma.Rezervasyonlar(context)
                .AnyAsync(r => r.KlinikId == klinik.Id, cancellationToken))
            return KayitSonucu.Hata(
                "Bekleyen veya onaylı randevular varken klinik kapatılamaz. Önce randevuları yönetin.");
        klinik.Ad = input.Ad.Trim();
        klinik.Telefon = input.Telefon.Trim();
        klinik.Eposta = BosIseNull(input.Eposta);
        klinik.Adres = input.Adres.Trim();
        klinik.Aciklama = BosIseNull(input.Aciklama);
        klinik.Aktif = input.Aktif;
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return KayitSonucu.Tamam(klinik.Id);
    }

    public async Task<KayitSonucu> SaatleriKaydetAsync(int klinikId,
        HaftalikCalismaInputModel input, CancellationToken cancellationToken)
    {
        try
        {
            // Hekim müsaitliği yazan servisle aynı SQLite yazma kilidini alır.
            await using var transaction =
                await context.Database.BeginTransactionAsync(cancellationToken);
            var klinik = await context.Klinikler.Include(k => k.CalismaSaatleri)
                .SingleOrDefaultAsync(k => k.Id == klinikId, cancellationToken);
            if (klinik is null) return KayitSonucu.Yok();
            var hatalar = Dogrula(input);
            if (hatalar.Count > 0) return KayitSonucu.Gecersiz(hatalar);
            for (var i = 0; i < input.Gunler.Count; i++)
            {
                foreach (var hata in Dogrula(input.Gunler[i]))
                    hatalar.Add(new ValidationResult(hata.ErrorMessage,
                        hata.MemberNames.Select(alan => $"Gunler[{i}].{alan}")));
            }
            if (hatalar.Count > 0) return KayitSonucu.Gecersiz(hatalar);

            var randevular = await RandevuPlanKoruma.Rezervasyonlar(context)
                .Where(r => r.KlinikId == klinikId).ToListAsync(cancellationToken);
            if (randevular.Any(r => input.Gunler.Any(g => g.Gun == r.RandevuTarihi.DayOfWeek &&
                    (g.Kapali || r.BaslangicSaati < g.AcilisSaati || r.BitisSaati > g.KapanisSaati))))
                return KayitSonucu.Hata(
                    "Yeni çalışma saatleri bekleyen/onaylı randevuyla çelişiyor. Önce randevuyu yönetin.");

            var hekimSaatleri = await context.VeterinerMusaitlikleri.AsNoTracking()
                .Where(m => m.Veteriner.KlinikId == klinikId)
                .Select(m => new { m.Gun, m.BaslangicSaati, m.BitisSaati })
                .ToListAsync(cancellationToken);
            for (var i = 0; i < input.Gunler.Count; i++)
            {
                var gun = input.Gunler[i];
                if (hekimSaatleri.Any(m => m.Gun == gun.Gun &&
                        (gun.Kapali || m.BaslangicSaati < gun.AcilisSaati!.Value ||
                         m.BitisSaati > gun.KapanisSaati!.Value)))
                    return KayitSonucu.Hata(
                        $"{HaftaGunleri.Ad(gun.Gun)} günü kayıtlı hekim müsaitlikleri " +
                        "bu saatlerle çelişiyor. Önce hekim saatlerini düzenleyin; " +
                        "klinik saatleri değiştirilmedi.", $"Gunler[{i}].KapanisSaati");
            }

            // Bütün hafta doğrulanmadan tek bir günün alanlarını değiştirmeyiz.
            foreach (var gun in input.Gunler)
            {
                var saat = klinik.CalismaSaatleri.SingleOrDefault(
                    s => s.Gun == gun.Gun);
                if (saat is null)
                {
                    saat = new KlinikCalismaSaati { Gun = gun.Gun };
                    klinik.CalismaSaatleri.Add(saat);
                }
                saat.Kapali = gun.Kapali;
                saat.AcilisSaati = gun.Kapali ? null : gun.AcilisSaati;
                saat.KapanisSaati = gun.Kapali ? null : gun.KapanisSaati;
            }
            var sonuc = await KaydetAsync(klinikId, cancellationToken);
            if (sonuc.Basarili) await transaction.CommitAsync(cancellationToken);
            return sonuc;
        }
        catch (DbUpdateException e) when (e.InnerException is SqliteException
            { SqliteErrorCode: 5 or 6 })
        {
            context.ChangeTracker.Clear();
            return KayitSonucu.Hata(
                "Başka bir kayıt işlemi sürüyor. Kısa bir süre sonra tekrar deneyin.");
        }
        catch (SqliteException e) when (e.SqliteErrorCode is 5 or 6)
        {
            context.ChangeTracker.Clear();
            return KayitSonucu.Hata(
                "Başka bir kayıt işlemi sürüyor. Kısa bir süre sonra tekrar deneyin.");
        }
    }

    public async Task<IReadOnlyList<Hizmet>> HizmetleriListeleAsync(string? arama,
        CancellationToken cancellationToken)
    {
        var query = context.Hizmetler.AsNoTracking().Include(h => h.Klinik)
            .AsQueryable();
        if (!string.IsNullOrWhiteSpace(arama))
        {
            var metin = arama.Trim();
            query = query.Where(h => h.Ad.Contains(metin));
        }
        return await query.OrderBy(h => h.Ad).ThenBy(h => h.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<Hizmet?> HizmetGetirAsync(int id,
        CancellationToken cancellationToken) =>
        context.Hizmetler.AsNoTracking().Include(h => h.Klinik)
            .SingleOrDefaultAsync(h => h.Id == id, cancellationToken);

    public Task<KayitSonucu> HizmetKaydetAsync(int? id,
        HizmetInputModel input, CancellationToken cancellationToken) =>
        YetkiliIslem.YazAsync(context, async () =>
    {
        var hizmet = id.HasValue
            ? await context.Hizmetler.SingleOrDefaultAsync(
                h => h.Id == id.Value, cancellationToken) : new Hizmet();
        if (hizmet is null) return KayitSonucu.Yok();
        var hatalar = Dogrula(input);
        if (hatalar.Count > 0) return KayitSonucu.Gecersiz(hatalar);
        if (!await context.Klinikler.AnyAsync(k => k.Id == input.KlinikId,
                cancellationToken))
            return KayitSonucu.Hata("Seçilen klinik bulunamadı.", "KlinikId");
        if (id.HasValue && hizmet.KlinikId != input.KlinikId)
            return KayitSonucu.Hata(
                "Hizmetin bağlı olduğu klinik bu formdan değiştirilemez.",
                "KlinikId");
        if (id.HasValue && !input.Aktif && await RandevuPlanKoruma.Rezervasyonlar(context)
                .AnyAsync(r => r.HizmetId == id.Value, cancellationToken))
            return KayitSonucu.Hata(
                "Bekleyen veya onaylı randevusu bulunan hizmet pasife alınamaz.");
        hizmet.Ad = input.Ad.Trim();
        hizmet.Aciklama = BosIseNull(input.Aciklama);
        hizmet.SureDakika = input.SureDakika!.Value;
        hizmet.Ucret = input.Ucret!.Value;
        hizmet.Aktif = input.Aktif;
        hizmet.KlinikId = input.KlinikId;
        if (!id.HasValue) context.Hizmetler.Add(hizmet);
        var sonuc = await KaydetAsync(hizmet.Id, cancellationToken);
        return sonuc.Basarili ? KayitSonucu.Tamam(hizmet.Id) : sonuc;
    }, cancellationToken);

    public async Task<KayitSonucu> HizmetSilAsync(int id,
        CancellationToken cancellationToken)
    {
        var hizmet = await context.Hizmetler.SingleOrDefaultAsync(
            h => h.Id == id, cancellationToken);
        if (hizmet is null) return KayitSonucu.Yok();
        if (await context.VeterinerHizmetleri.AnyAsync(
                a => a.HizmetId == id, cancellationToken))
            return KayitSonucu.Hata(
                "Bu hizmet hekimlere atanmış. Önce atamaları kaldırın " +
                "veya hizmeti pasife alın.");
        context.Hizmetler.Remove(hizmet);
        return await KaydetAsync(id, cancellationToken);
    }

    private async Task<KayitSonucu> KaydetAsync(int id,
        CancellationToken cancellationToken)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
            return KayitSonucu.Tamam(id);
        }
        catch (DbUpdateConcurrencyException)
        {
            context.ChangeTracker.Clear();
            return KayitSonucu.Yok();
        }
        catch (DbUpdateException e) when (e.InnerException is SqliteException
            { SqliteExtendedErrorCode: 787 or 1811 })
        {
            context.ChangeTracker.Clear();
            return KayitSonucu.Hata(
                "Bağlı kayıt değiştiği için işlem tamamlanamadı. Sayfayı yenileyin.");
        }
    }

    private static List<ValidationResult> Dogrula(object input)
    {
        var hatalar = new List<ValidationResult>();
        Validator.TryValidateObject(input, new ValidationContext(input),
            hatalar, validateAllProperties: true);
        return hatalar;
    }
    private static string? BosIseNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
