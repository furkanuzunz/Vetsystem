using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Vetsystem.Data;

namespace Vetsystem.Services;

// Sahiplik kontrolü ile yazım arasına hesap bağlantısını değiştiren bir istek giremez.
internal static class YetkiliIslem
{
    internal static async Task<KayitSonucu> YazAsync(ApplicationDbContext context,
        Func<Task<KayitSonucu>> islem, CancellationToken cancellationToken,
        bool cakismaOlarakIsle = false)
    {
        try
        {
            if (context.Database.CurrentTransaction is not null)
                return await islem();
            await using var transaction =
                await context.Database.BeginTransactionAsync(cancellationToken);
            var sonuc = await islem();
            if (sonuc.Basarili)
                await transaction.CommitAsync(cancellationToken);
            else
                context.ChangeTracker.Clear();
            return sonuc;
        }
        catch (DbUpdateConcurrencyException)
        {
            context.ChangeTracker.Clear();
            return cakismaOlarakIsle
                ? KayitSonucu.Cakisma(
                    "Kayıt başka bir işlem tarafından değiştirildi. Yenileyip tekrar deneyin.")
                : KayitSonucu.Yok();
        }
        catch (SqliteException error) when (error.SqliteErrorCode == 19)
        {
            context.ChangeTracker.Clear();
            return Hata(
                "Kayıt bağlantısı veya rezervasyon bilgileri değişti. " +
                "Sayfayı yenileyip tekrar deneyin.");
        }
        catch (DbUpdateException error) when (error.InnerException is
            SqliteException { SqliteErrorCode: 19 })
        {
            context.ChangeTracker.Clear();
            return Hata(
                "Kayıt bağlantısı değiştiği için işlem tamamlanamadı. " +
                "Sayfayı yenileyip tekrar deneyin.");
        }
        catch (DbUpdateException error) when (error.InnerException is
            SqliteException { SqliteErrorCode: 5 or 6 })
        {
            context.ChangeTracker.Clear();
            return Hata(
                "Başka bir kayıt işlemi sürüyor. Biraz sonra tekrar deneyin.");
        }
        catch (SqliteException error) when (error.SqliteErrorCode is 5 or 6)
        {
            context.ChangeTracker.Clear();
            return Hata(
                "Başka bir kayıt işlemi sürüyor. Biraz sonra tekrar deneyin.");
        }

        KayitSonucu Hata(string mesaj) => cakismaOlarakIsle
            ? KayitSonucu.Cakisma(mesaj) : KayitSonucu.Hata(mesaj);
    }
}
