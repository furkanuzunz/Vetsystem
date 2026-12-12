using Microsoft.EntityFrameworkCore;
using Vetsystem.Data;
using Vetsystem.Models.Entities;

namespace Vetsystem.Services;

// Saat veya atama değişiklikleri mevcut rezervasyonları sessizce geçersiz kılamaz.
internal static class RandevuPlanKoruma
{
    internal static IQueryable<Randevu> Rezervasyonlar(ApplicationDbContext db) =>
        db.Randevular.AsNoTracking().Where(r =>
            r.Durum == RandevuDurumu.OnayBekliyor || r.Durum == RandevuDurumu.Onaylandi);
}
