using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Vetsystem.Mcp.Authorization;
using Vetsystem.Mcp.Models;
using Vetsystem.Models.Api;
using Vetsystem.Security;
using Vetsystem.Services;

namespace Vetsystem.Mcp.Tools;

[McpServerToolType, Authorize(Policy = McpAuthorization.Policy)]
public sealed class VetsystemAppointmentTools(IApiRandevuService randevular,
    IIstekKullanicisi actor, ILogger<VetsystemAppointmentTools> logger)
{
    [McpServerTool(Name = "randevu_olustur", ReadOnly = false, Destructive = false,
        Idempotent = false, OpenWorld = false, UseStructuredContent = true,
        OutputSchemaType = typeof(RandevuDto))]
    [Description("VERİ YAZAR: yetkili kullanıcı adına OnayBekliyor randevusu " +
        "oluşturur. Kullanıcı onayından sonra çağırınız. Tarih yyyy-MM-dd, saat " +
        "HH:mm Türkiye saatidir. Ücret, süre, bitiş ve durum sunucudan gelir. " +
        "Aynı çağrıyı körlemesine tekrarlamayınız; yanıt kaybolursa önce mevcut " +
        "randevuyu kontrol ediniz. Uygunluk transaction içinde yeniden denetlenir.")]
    public async Task<CallToolResult> RandevuOlusturAsync(
        [Range(1, int.MaxValue)] int evcilHayvanId,
        [Range(1, int.MaxValue)] int hizmetId,
        [Range(1, int.MaxValue)] int veterinerId,
        [Description("Türkiye takviminde yyyy-MM-dd.")] string randevuTarihi,
        [Description("Türkiye saatinde HH:mm; saniye içermez.")] string baslangicSaati,
        [StringLength(2000)] string? aciklama = null,
        CancellationToken cancellationToken = default)
    {
        if (!McpToolResults.Izinli(actor))
            return McpToolResults.Hata(403, "Bu işlem için yetkiniz yok.");
        if (!DateOnly.TryParseExact(randevuTarihi, "yyyy-MM-dd",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ||
            !TimeOnly.TryParseExact(baslangicSaati, "HH:mm",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var start))
            return McpToolResults.Dogrulama([new ValidationResult(
                "Geçerli yyyy-MM-dd tarih ve HH:mm saat veriniz.",
                ["RandevuTarihi", "BaslangicSaati"])]);
        var input = new RandevuOlusturDto { EvcilHayvanId = evcilHayvanId,
            HizmetId = hizmetId, VeterinerId = veterinerId, RandevuTarihi = date,
            BaslangicSaati = start, Aciklama = aciklama };
        var errors = SaglikErisimi.Dogrula(input);
        if (errors.Count != 0) return McpToolResults.Dogrulama(errors);
        try
        {
            // Ortak wrapper gerçek IRandevuService transaction'ına delege eder.
            var result = await randevular.OlusturAsync(input, cancellationToken);
            if (result.Bulunamadi) return McpToolResults.Hata(404, "Kayıt bulunamadı.");
            if (!result.Basarili)
                return result.HataTuru == KayitHataTuru.Cakisma
                    ? McpToolResults.Hata(409, result.Hatalar.FirstOrDefault()?.ErrorMessage
                        ?? "Seçilen randevu artık uygun değil.")
                    : McpToolResults.Dogrulama(result.Hatalar);
            var saved = await randevular.GetirAsync(result.Id!.Value, cancellationToken);
            return saved is null ? McpToolResults.Hata(404, "Kayıt bulunamadı.")
                : McpToolResults.Sonuc(saved);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            logger.LogError(e, "MCP randevu işlemi tamamlanamadı.");
            // Commit sonrası yanıt kaybı dahil, istemciye otomatik tekrar önerilmez.
            return McpToolResults.Hata(500,
                "İşlem sonucu doğrulanamadı; tekrar göndermeden randevuları kontrol ediniz.");
        }
    }
}
