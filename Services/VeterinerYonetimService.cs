using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Vetsystem.Data;
using Vetsystem.Models;
using Vetsystem.Models.Entities;
using Vetsystem.Models.InputModels;

namespace Vetsystem.Services;

public class VeterinerYonetimService(ApplicationDbContext context)
    : IVeterinerYonetimService
{
    public async Task<IReadOnlyList<Veteriner>> ListeleAsync(string? arama,
        CancellationToken cancellationToken)
    {
        var query = context.Veterinerler.AsNoTracking()
            .Include(v => v.Klinik)
            .Include(v => v.Uzmanliklar).ThenInclude(a => a.Uzmanlik)
            .AsSplitQuery();
        if (!string.IsNullOrWhiteSpace(arama))
        {
            var metin = arama.Trim();
            query = query.Where(v => (v.Ad + " " + v.Soyad).Contains(metin) ||
                v.Uzmanliklar.Any(a => a.Uzmanlik.Ad.Contains(metin)));
        }
        return await query.OrderBy(v => v.Ad).ThenBy(v => v.Soyad)
            .ThenBy(v => v.Id).ToListAsync(cancellationToken);
    }

    public Task<Veteriner?> GetirAsync(int id,
        CancellationToken cancellationToken) =>
        context.Veterinerler.AsNoTracking()
            .Include(v => v.Klinik).ThenInclude(k => k.CalismaSaatleri)
            .Include(v => v.Uzmanliklar).ThenInclude(a => a.Uzmanlik)
            .Include(v => v.Hizmetler).ThenInclude(a => a.Hizmet)
            .Include(v => v.Musaitlikler).AsSplitQuery()
            .SingleOrDefaultAsync(v => v.Id == id, cancellationToken);

    public Task<KayitSonucu> KaydetAsync(int? id, VeterinerInputModel input,
        CancellationToken cancellationToken) => YazAsync(async () =>
    {
        var veteriner = id.HasValue
            ? await context.Veterinerler.SingleOrDefaultAsync(
                v => v.Id == id.Value, cancellationToken) : new Veteriner();
        if (veteriner is null) return KayitSonucu.Yok();
        var hatalar = Dogrula(input);
        if (hatalar.Count > 0) return KayitSonucu.Gecersiz(hatalar);
        if (!await context.Klinikler.AnyAsync(k => k.Id == input.KlinikId,
                cancellationToken))
            return KayitSonucu.Hata("Seçilen klinik bulunamadı.", "KlinikId");
        if (id.HasValue && veteriner.KlinikId != input.KlinikId)
            return KayitSonucu.Hata(
                "Hekimin bağlı olduğu klinik bu formdan değiştirilemez.",
                "KlinikId");

        if (id.HasValue && !input.Aktif && await RandevuPlanKoruma.Rezervasyonlar(context)
                .AnyAsync(r => r.VeterinerId == id.Value, cancellationToken))
            return KayitSonucu.Hata(
                "Bekleyen veya onaylı randevuları bulunan hekim pasife alınamaz.");
        // Entity'yi formdan doğrudan bağlamak yerine izinli alanları eşleriz.
        veteriner.Ad = input.Ad.Trim();
        veteriner.Soyad = input.Soyad.Trim();
        veteriner.Telefon = input.Telefon.Trim();
        veteriner.Eposta = BosIseNull(input.Eposta);
        veteriner.Aciklama = BosIseNull(input.Aciklama);
        veteriner.Aktif = input.Aktif;
        veteriner.KlinikId = input.KlinikId;
        if (!id.HasValue) context.Veterinerler.Add(veteriner);
        await context.SaveChangesAsync(cancellationToken);
        return KayitSonucu.Tamam(veteriner.Id);
    }, cancellationToken);

    public Task<KayitSonucu> SilAsync(int id,
        CancellationToken cancellationToken) => YazAsync(async () =>
    {
        var veteriner = await context.Veterinerler.SingleOrDefaultAsync(
            v => v.Id == id, cancellationToken);
        if (veteriner is null) return KayitSonucu.Yok();
        if (await context.Randevular.AnyAsync(r => r.VeterinerId == id, cancellationToken))
            return KayitSonucu.Hata("Randevu geçmişi bulunan hekim silinemez.");
        if (await context.MuayeneKayitlari.AnyAsync(
                m => m.VeterinerId == id, cancellationToken))
            return KayitSonucu.Hata(
                "Hekime ait geçmiş muayene kayıtları var. " +
                "Geçmiş korunur; gerekirse hekimi pasife alın.");
        if (await context.VeterinerUzmanliklari.AnyAsync(
                a => a.VeterinerId == id, cancellationToken) ||
            await context.VeterinerHizmetleri.AnyAsync(
                a => a.VeterinerId == id, cancellationToken) ||
            await context.VeterinerMusaitlikleri.AnyAsync(
                m => m.VeterinerId == id, cancellationToken))
            return KayitSonucu.Hata(
                "Hekimin bağlı uzmanlık, hizmet veya müsaitlik kayıtları var. " +
                "Önce bu ilişkileri kaldırın veya hekimi pasife alın.");
        context.Veterinerler.Remove(veteriner);
        await context.SaveChangesAsync(cancellationToken);
        return KayitSonucu.Tamam(id);
    }, cancellationToken);

    public Task<KayitSonucu> AtamalariKaydetAsync(int id,
        VeterinerAtamaInputModel input, CancellationToken cancellationToken) =>
        YazAsync(async () =>
    {
        var veteriner = await context.Veterinerler
            .Include(v => v.Uzmanliklar).Include(v => v.Hizmetler)
            .AsSplitQuery().SingleOrDefaultAsync(
                v => v.Id == id, cancellationToken);
        if (veteriner is null) return KayitSonucu.Yok();
        var hatalar = Dogrula(input);
        if (hatalar.Count > 0) return KayitSonucu.Gecersiz(hatalar);
        var uzmanlikSayisi = await context.Uzmanliklar.CountAsync(
            u => input.UzmanlikIdleri.Contains(u.Id), cancellationToken);
        if (uzmanlikSayisi != input.UzmanlikIdleri.Count)
            return KayitSonucu.Hata(
                "Seçilen uzmanlıklardan biri bulunamadı.", "UzmanlikIdleri");
        var hizmetler = await context.Hizmetler
            .Where(h => input.HizmetIdleri.Contains(h.Id))
            .Select(h => new { h.Id, h.KlinikId }).ToListAsync(cancellationToken);
        if (hizmetler.Count != input.HizmetIdleri.Count)
            return KayitSonucu.Hata(
                "Seçilen hizmetlerden biri bulunamadı.", "HizmetIdleri");
        if (hizmetler.Any(h => h.KlinikId != veteriner.KlinikId))
            return KayitSonucu.Hata(
                "Yalnızca hekimin kendi kliniğindeki hizmetler atanabilir.",
                "HizmetIdleri");

        if (await RandevuPlanKoruma.Rezervasyonlar(context).AnyAsync(r =>
                r.VeterinerId == id && !input.HizmetIdleri.Contains(r.HizmetId), cancellationToken))
            return KayitSonucu.Hata(
                "Bekleyen/onaylı randevunun hizmet ataması kaldırılamaz.", "HizmetIdleri");
        // Seçili kalan bağlantılar korunur; yalnız fark eklenir veya kaldırılır.
        foreach (var eski in veteriner.Uzmanliklar
                     .Where(a => !input.UzmanlikIdleri.Contains(a.UzmanlikId))
                     .ToList())
        {
            veteriner.Uzmanliklar.Remove(eski);
            context.VeterinerUzmanliklari.Remove(eski);
        }
        foreach (var uzmanlikId in input.UzmanlikIdleri)
            if (!veteriner.Uzmanliklar.Any(a => a.UzmanlikId == uzmanlikId))
                veteriner.Uzmanliklar.Add(new VeterinerUzmanlik
                    { UzmanlikId = uzmanlikId });
        foreach (var eski in veteriner.Hizmetler
                     .Where(a => !input.HizmetIdleri.Contains(a.HizmetId)).ToList())
        {
            veteriner.Hizmetler.Remove(eski);
            context.VeterinerHizmetleri.Remove(eski);
        }
        foreach (var hizmetId in input.HizmetIdleri)
            if (!veteriner.Hizmetler.Any(a => a.HizmetId == hizmetId))
                veteriner.Hizmetler.Add(new VeterinerHizmet
                    { HizmetId = hizmetId, KlinikId = veteriner.KlinikId });
        // Pasif atamalar plan olarak saklanabilir; randevu aday sorgusu bunları eler.
        await context.SaveChangesAsync(cancellationToken);
        return KayitSonucu.Tamam(id);
    }, cancellationToken);

    public async Task<IReadOnlyList<Uzmanlik>> UzmanliklariListeleAsync(
        CancellationToken cancellationToken) =>
        await context.Uzmanliklar.AsNoTracking().OrderBy(u => u.Ad)
            .ThenBy(u => u.Id).ToListAsync(cancellationToken);

    public Task<Uzmanlik?> UzmanlikGetirAsync(int id,
        CancellationToken cancellationToken) =>
        context.Uzmanliklar.AsNoTracking().Include(u => u.Veterinerler)
            .ThenInclude(a => a.Veteriner)
            .SingleOrDefaultAsync(u => u.Id == id, cancellationToken);

    public Task<KayitSonucu> UzmanlikKaydetAsync(int? id,
        UzmanlikInputModel input, CancellationToken cancellationToken) =>
        YazAsync(async () =>
    {
        var uzmanlik = id.HasValue
            ? await context.Uzmanliklar.SingleOrDefaultAsync(
                u => u.Id == id.Value, cancellationToken) : new Uzmanlik();
        if (uzmanlik is null) return KayitSonucu.Yok();
        var hatalar = Dogrula(input);
        if (hatalar.Count > 0) return KayitSonucu.Gecersiz(hatalar);
        var normalizeAd = input.Ad.Trim().Normalize(NormalizationForm.FormKC)
            .ToUpper(CultureInfo.GetCultureInfo("tr-TR"));
        if (normalizeAd.Length > 120)
            return KayitSonucu.Hata(
                "Uzmanlık adının normalleştirilmiş hali çok uzun.", "Ad");
        var haricId = id ?? 0;
        if (await context.Uzmanliklar.AnyAsync(
                u => u.NormalizeAd == normalizeAd && u.Id != haricId,
                cancellationToken))
            return KayitSonucu.Hata("Bu uzmanlık adı zaten kayıtlı.", "Ad");
        uzmanlik.Ad = input.Ad.Trim();
        uzmanlik.NormalizeAd = normalizeAd;
        uzmanlik.Aciklama = BosIseNull(input.Aciklama);
        if (!id.HasValue) context.Uzmanliklar.Add(uzmanlik);
        await context.SaveChangesAsync(cancellationToken);
        return KayitSonucu.Tamam(uzmanlik.Id);
    }, cancellationToken);

    public Task<KayitSonucu> UzmanlikSilAsync(int id,
        CancellationToken cancellationToken) => YazAsync(async () =>
    {
        var uzmanlik = await context.Uzmanliklar.SingleOrDefaultAsync(
            u => u.Id == id, cancellationToken);
        if (uzmanlik is null) return KayitSonucu.Yok();
        if (await context.VeterinerUzmanliklari.AnyAsync(
                a => a.UzmanlikId == id, cancellationToken))
            return KayitSonucu.Hata(
                "Bu uzmanlık hekimlere atanmış. Silmeden önce atamaları kaldırın.");
        context.Uzmanliklar.Remove(uzmanlik);
        await context.SaveChangesAsync(cancellationToken);
        return KayitSonucu.Tamam(id);
    }, cancellationToken);

    public Task<VeterinerMusaitlik?> MusaitlikGetirAsync(int id,
        CancellationToken cancellationToken) =>
        context.VeterinerMusaitlikleri.AsNoTracking()
            .Include(m => m.Veteriner).ThenInclude(v => v.Klinik)
            .ThenInclude(k => k.CalismaSaatleri)
            .SingleOrDefaultAsync(m => m.Id == id, cancellationToken);

    public Task<KayitSonucu> MusaitlikKaydetAsync(int veterinerId, int? id,
        MusaitlikInputModel input, CancellationToken cancellationToken) =>
        YazAsync(async () =>
    {
        var veteriner = await context.Veterinerler.SingleOrDefaultAsync(
            v => v.Id == veterinerId, cancellationToken);
        if (veteriner is null) return KayitSonucu.Yok();
        var musaitlik = id.HasValue
            ? await context.VeterinerMusaitlikleri.SingleOrDefaultAsync(
                m => m.Id == id.Value && m.VeterinerId == veterinerId,
                cancellationToken) : new VeterinerMusaitlik();
        if (musaitlik is null) return KayitSonucu.Yok();
        var hatalar = Dogrula(input);
        if (hatalar.Count > 0) return KayitSonucu.Gecersiz(hatalar);
        var klinikSaati = await context.KlinikCalismaSaatleri
            .SingleOrDefaultAsync(s => s.KlinikId == veteriner.KlinikId &&
                s.Gun == input.Gun, cancellationToken);
        if (klinikSaati is null || klinikSaati.Kapali ||
            klinikSaati.AcilisSaati is null || klinikSaati.KapanisSaati is null)
            return KayitSonucu.Hata(
                "Klinik seçilen gün kapalı. Önce klinik çalışma saatlerini düzenleyin.",
                "Gun");
        var baslangic = input.BaslangicSaati!.Value;
        var bitis = input.BitisSaati!.Value;
        if (baslangic < klinikSaati.AcilisSaati.Value ||
            bitis > klinikSaati.KapanisSaati.Value)
            return KayitSonucu.Hata(
                "Müsaitlik aralığı kliniğin açık olduğu saatler içinde olmalıdır.",
                "BaslangicSaati");
        var haricId = id ?? 0;
        // [başlangıç, bitiş): 12:00'de bitenle 12:00'de başlayan çakışmaz.
        var cakisma = await context.VeterinerMusaitlikleri.AnyAsync(m =>
            m.VeterinerId == veterinerId && m.Gun == input.Gun &&
            m.Id != haricId && m.BaslangicSaati < bitis &&
            baslangic < m.BitisSaati, cancellationToken);
        if (cakisma)
            return KayitSonucu.Hata(
                "Bu hekimin aynı gün başka bir müsaitlik aralığıyla çakışıyor.",
                "BaslangicSaati");
        if (id.HasValue)
        {
            var oldDay = musaitlik.Gun;
            var reservations = await RandevuPlanKoruma.Rezervasyonlar(context)
                .Where(r => r.VeterinerId == veterinerId).ToListAsync(cancellationToken);
            var otherRanges = await context.VeterinerMusaitlikleri.AsNoTracking()
                .Where(m => m.VeterinerId == veterinerId && m.Id != id.Value)
                .ToListAsync(cancellationToken);
            if (reservations.Any(r => r.RandevuTarihi.DayOfWeek == oldDay &&
                    !(input.Gun == oldDay && baslangic <= r.BaslangicSaati && r.BitisSaati <= bitis) &&
                    !otherRanges.Any(m => m.Gun == oldDay &&
                        m.BaslangicSaati <= r.BaslangicSaati && r.BitisSaati <= m.BitisSaati)))
                return KayitSonucu.Hata("Müsaitlik değişikliği mevcut randevuyla çelişiyor.");
        }
        musaitlik.VeterinerId = veterinerId;
        musaitlik.Gun = input.Gun;
        musaitlik.BaslangicSaati = baslangic;
        musaitlik.BitisSaati = bitis;
        if (!id.HasValue) context.VeterinerMusaitlikleri.Add(musaitlik);
        await context.SaveChangesAsync(cancellationToken);
        return KayitSonucu.Tamam(musaitlik.Id);
    }, cancellationToken);

    public Task<KayitSonucu> MusaitlikSilAsync(int id,
        CancellationToken cancellationToken) => YazAsync(async () =>
    {
        var musaitlik = await context.VeterinerMusaitlikleri
            .SingleOrDefaultAsync(m => m.Id == id, cancellationToken);
        if (musaitlik is null) return KayitSonucu.Yok();
        var reservations = await RandevuPlanKoruma.Rezervasyonlar(context)
            .Where(r => r.VeterinerId == musaitlik.VeterinerId).ToListAsync(cancellationToken);
        if (reservations.Any(r => r.RandevuTarihi.DayOfWeek == musaitlik.Gun &&
                musaitlik.BaslangicSaati <= r.BaslangicSaati && r.BitisSaati <= musaitlik.BitisSaati))
            return KayitSonucu.Hata("Bu müsaitlik aralığında bekleyen/onaylı randevu var.");
        context.VeterinerMusaitlikleri.Remove(musaitlik);
        await context.SaveChangesAsync(cancellationToken);
        return KayitSonucu.Tamam(id);
    }, cancellationToken);

    public async Task<IReadOnlyList<Veteriner>> HizmetiSunanVeterinerleriGetirAsync(
        int hizmetId, CancellationToken cancellationToken) =>
        await context.Veterinerler.AsNoTracking()
            .Include(v => v.Klinik)
            .Include(v => v.Uzmanliklar).ThenInclude(a => a.Uzmanlik)
            .Where(v => v.Aktif && v.Hizmetler.Any(a =>
                a.HizmetId == hizmetId && a.Hizmet.Aktif &&
                a.Hizmet.KlinikId == v.KlinikId))
            .AsSplitQuery().OrderBy(v => v.Ad).ThenBy(v => v.Soyad)
            .ThenBy(v => v.Id).ToListAsync(cancellationToken);

    public async Task<VeterinerGunlukPlan?> GunlukPlanGetirAsync(int veterinerId,
        DateOnly tarih, int? hizmetId, CancellationToken cancellationToken)
    {
        var veteriner = await context.Veterinerler.AsNoTracking()
            .SingleOrDefaultAsync(v => v.Id == veterinerId, cancellationToken);
        if (veteriner is null) return null;
        var gun = tarih.DayOfWeek;
        var klinikSaati = await context.KlinikCalismaSaatleri.AsNoTracking()
            .SingleOrDefaultAsync(s => s.KlinikId == veteriner.KlinikId &&
                s.Gun == gun, cancellationToken);
        var klinikAcik = klinikSaati is { Kapali: false,
            AcilisSaati: not null, KapanisSaati: not null } &&
            klinikSaati.KapanisSaati > klinikSaati.AcilisSaati;
        bool? hizmetAktif = null;
        var hizmetAtanmis = false;
        if (hizmetId.HasValue)
        {
            var hizmet = await context.Hizmetler.AsNoTracking()
                .SingleOrDefaultAsync(h => h.Id == hizmetId.Value,
                    cancellationToken);
            hizmetAktif = hizmet?.Aktif ?? false;
            hizmetAtanmis = await context.VeterinerHizmetleri.AnyAsync(a =>
                a.VeterinerId == veterinerId && a.HizmetId == hizmetId.Value,
                cancellationToken);
        }
        var araliklar = await context.VeterinerMusaitlikleri.AsNoTracking()
            .Where(m => m.VeterinerId == veterinerId && m.Gun == gun)
            .OrderBy(m => m.BaslangicSaati)
            .Select(m => new PlanSaatAraligi(m.BaslangicSaati, m.BitisSaati))
            .ToListAsync(cancellationToken);
        // Planı ve aktiflik bilgilerini ayrı döndürür; boş randevu saati hesaplamaz.
        return new VeterinerGunlukPlan(veterinerId, tarih, veteriner.Aktif,
            klinikAcik, hizmetAktif, hizmetAtanmis, araliklar);
    }

    private async Task<KayitSonucu> YazAsync(Func<Task<KayitSonucu>> islem,
        CancellationToken cancellationToken)
    {
        try
        {
            // Yetkili sarmalayıcı sahiplik kontrolünden önce işlem açmış olabilir.
            // Bu durumda commit/rollback sorumluluğu çağıran sarmalayıcıdadır.
            if (context.Database.CurrentTransaction is not null)
                return await islem();
            // SQLite'ın varsayılan yazma transaction'ı ilk okumadan önce başlar.
            // Böylece kontrol ile kayıt arasına başka bir yazıcı giremez.
            await using var transaction =
                await context.Database.BeginTransactionAsync(cancellationToken);
            var sonuc = await islem();
            if (sonuc.Basarili)
                await transaction.CommitAsync(cancellationToken);
            return sonuc;
        }
        catch (DbUpdateConcurrencyException)
        {
            context.ChangeTracker.Clear();
            return KayitSonucu.Yok();
        }
        catch (DbUpdateException e) when (e.InnerException is SqliteException
            { SqliteErrorCode: 19 })
        {
            context.ChangeTracker.Clear();
            return KayitSonucu.Hata(
                "Kayıt ilişkileri veya alan kuralları değiştiği için işlem " +
                "tamamlanamadı. Sayfayı yenileyip seçimleri kontrol edin.");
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
