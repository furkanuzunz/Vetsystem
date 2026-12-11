using System.ComponentModel.DataAnnotations;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Vetsystem.Data;
using Vetsystem.Models;
using Vetsystem.Models.Entities;
using Vetsystem.Models.InputModels;

namespace Vetsystem.Services;

public class KlinikKayitService(ApplicationDbContext context)
    : IKlinikKayitService
{
    public async Task<IReadOnlyList<HayvanSahibiSatiri>> SahipleriListeleAsync(
        string? arama, CancellationToken cancellationToken)
    {
        var query = context.HayvanSahipleri.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(arama))
        {
            var metin = arama.Trim();
            query = query.Where(s =>
                (s.Ad + " " + s.Soyad).Contains(metin) ||
                s.Telefon.Contains(metin));
        }

        return await query.OrderBy(s => s.Ad).ThenBy(s => s.Soyad)
            .ThenBy(s => s.Id)
            .Select(s => new HayvanSahibiSatiri(s.Id, s.Ad, s.Soyad,
                s.Telefon, s.Eposta, s.EvcilHayvanlar.Count))
            .ToListAsync(cancellationToken);
    }

    public Task<HayvanSahibi?> SahipGetirAsync(
        int id, CancellationToken cancellationToken) =>
        context.HayvanSahipleri.AsNoTracking()
            .Include(s => s.EvcilHayvanlar.OrderBy(h => h.Ad))
            .SingleOrDefaultAsync(s => s.Id == id, cancellationToken);

    public async Task<IReadOnlyList<SahipSecenegi>> SahipSecenekleriAsync(
        CancellationToken cancellationToken) =>
        await context.HayvanSahipleri.AsNoTracking()
            .OrderBy(s => s.Ad).ThenBy(s => s.Soyad).ThenBy(s => s.Id)
            .Select(s => new SahipSecenegi(s.Id, s.Ad + " " + s.Soyad))
            .ToListAsync(cancellationToken);

    public async Task<KayitSonucu> SahipKaydetAsync(
        int? id, HayvanSahibiInputModel input,
        CancellationToken cancellationToken)
    {
        var sahip = id.HasValue
            ? await context.HayvanSahipleri.SingleOrDefaultAsync(
                s => s.Id == id.Value, cancellationToken)
            : new HayvanSahibi();
        if (sahip is null) return KayitSonucu.Yok();

        var hatalar = Dogrula(input);
        if (hatalar.Count > 0) return KayitSonucu.Gecersiz(hatalar);

        // Kimlik ve ilişkiler formdan kopyalanmaz; yalnızca izinli alanlar.
        sahip.Ad = input.Ad.Trim();
        sahip.Soyad = input.Soyad.Trim();
        sahip.Telefon = input.Telefon.Trim();
        sahip.Eposta = BosIseNull(input.Eposta);
        if (!id.HasValue) context.HayvanSahipleri.Add(sahip);
        return await KaydetAsync(sahip.Id, () => sahip.Id,
            cancellationToken);
    }

    public async Task<KayitSonucu> SahipSilAsync(
        int id, CancellationToken cancellationToken)
    {
        var sahip = await context.HayvanSahipleri
            .SingleOrDefaultAsync(s => s.Id == id, cancellationToken);
        if (sahip is null) return KayitSonucu.Yok();

        if (await context.EvcilHayvanlar.AnyAsync(
                h => h.HayvanSahibiId == id, cancellationToken))
            return KayitSonucu.Hata(
                "Bu sahibin hayvanları var. Önce hayvanları başka bir " +
                "sahibe aktarın veya hayvan kayıtlarını kaldırın.");

        context.HayvanSahipleri.Remove(sahip);
        try
        {
            await context.SaveChangesAsync(cancellationToken);
            return KayitSonucu.Tamam(id);
        }
        catch (DbUpdateConcurrencyException)
        {
            return KayitSonucu.Yok();
        }
        catch (DbUpdateException error) when (IliskiHatasi(error))
        {
            // Kontrolden sonra başka bir istek hayvan eklemiş olabilir.
            context.Entry(sahip).State = EntityState.Unchanged;
            return KayitSonucu.Hata(
                "Sahibe bağlı hayvan bulunduğu için kayıt silinemedi.");
        }
    }

    public async Task<IReadOnlyList<EvcilHayvan>> HayvanlariListeleAsync(
        string? arama, CancellationToken cancellationToken)
    {
        var query = context.EvcilHayvanlar.AsNoTracking()
            .Include(h => h.HayvanSahibi).AsQueryable();
        if (!string.IsNullOrWhiteSpace(arama))
        {
            var metin = arama.Trim();
            query = query.Where(h => h.Ad.Contains(metin) ||
                h.Tur.Contains(metin) ||
                (h.HayvanSahibi.Ad + " " + h.HayvanSahibi.Soyad)
                    .Contains(metin));
        }

        return await query.OrderBy(h => h.Ad).ThenBy(h => h.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<EvcilHayvan?> HayvanGetirAsync(
        int id, CancellationToken cancellationToken) =>
        context.EvcilHayvanlar.AsNoTracking().Include(h => h.HayvanSahibi)
            .SingleOrDefaultAsync(h => h.Id == id, cancellationToken);

    public async Task<KayitSonucu> HayvanKaydetAsync(
        int? id, EvcilHayvanInputModel input,
        CancellationToken cancellationToken)
    {
        var hayvan = id.HasValue
            ? await context.EvcilHayvanlar.SingleOrDefaultAsync(
                h => h.Id == id.Value, cancellationToken)
            : new EvcilHayvan();
        if (hayvan is null) return KayitSonucu.Yok();

        var hatalar = Dogrula(input);
        if (hatalar.Count > 0) return KayitSonucu.Gecersiz(hatalar);
        if (!await context.HayvanSahipleri.AnyAsync(
                s => s.Id == input.HayvanSahibiId, cancellationToken))
            return KayitSonucu.Hata("Seçilen hayvan sahibi bulunamadı.",
                nameof(input.HayvanSahibiId));

        hayvan.Ad = input.Ad.Trim();
        hayvan.Tur = input.Tur.Trim();
        hayvan.Irk = BosIseNull(input.Irk);
        hayvan.DogumTarihi = input.DogumTarihi;
        hayvan.Kilo = input.Kilo!.Value;
        hayvan.HayvanSahibiId = input.HayvanSahibiId;
        if (!id.HasValue) context.EvcilHayvanlar.Add(hayvan);
        return await KaydetAsync(hayvan.Id, () => hayvan.Id,
            cancellationToken);
    }

    public async Task<KayitSonucu> HayvanSilAsync(
        int id, CancellationToken cancellationToken)
    {
        var hayvan = await context.EvcilHayvanlar
            .SingleOrDefaultAsync(h => h.Id == id, cancellationToken);
        if (hayvan is null) return KayitSonucu.Yok();
        if (await context.KlinikHastaKayitlari.AnyAsync(
                h => h.EvcilHayvanId == id, cancellationToken))
            return KayitSonucu.Hata(
                "Hayvanın klinik dosyası var. İlişkili sağlık kayıtları " +
                "korunduğu için hayvan şu anda silinemez.");
        context.EvcilHayvanlar.Remove(hayvan);
        try
        {
            await context.SaveChangesAsync(cancellationToken);
            return KayitSonucu.Tamam(id);
        }
        catch (DbUpdateConcurrencyException)
        {
            return KayitSonucu.Yok();
        }
        catch (DbUpdateException error) when (IliskiHatasi(error))
        {
            // Denetimden sonra eklenen klinik dosyasını FK de korur.
            context.ChangeTracker.Clear();
            return KayitSonucu.Hata(
                "Hayvanın ilişkili klinik kayıtları bulunduğu için kayıt silinemedi.");
        }
    }

    private async Task<KayitSonucu> KaydetAsync(
        int oncekiId, Func<int> kaydedilenId,
        CancellationToken cancellationToken)
    {
        try
        {
            await context.SaveChangesAsync(cancellationToken);
            return KayitSonucu.Tamam(kaydedilenId());
        }
        catch (DbUpdateConcurrencyException) when (oncekiId > 0)
        {
            return KayitSonucu.Yok();
        }
        catch (DbUpdateException error) when (IliskiHatasi(error))
        {
            return KayitSonucu.Hata(
                "Seçilen hayvan sahibi artık bulunamıyor. " +
                "Lütfen geçerli bir sahip seçin.",
                nameof(EvcilHayvanInputModel.HayvanSahibiId));
        }
    }

    private static bool IliskiHatasi(DbUpdateException error) =>
        error.InnerException is SqliteException
        { SqliteExtendedErrorCode: 787 or 1811 };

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
