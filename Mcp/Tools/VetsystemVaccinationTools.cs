using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Vetsystem.Mcp.Authorization;
using Vetsystem.Mcp.Models;
using Vetsystem.Mcp.Services;
using Vetsystem.Models.Api;
using Vetsystem.Security;
using Vetsystem.Services;

namespace Vetsystem.Mcp.Tools;

[McpServerToolType, Authorize(Policy = McpAuthorization.Policy)]
public sealed class VetsystemVaccinationTools(McpVaccinationCalendarService calendar,
    IIstekKullanicisi actor, ILogger<VetsystemVaccinationTools> logger)
{
    [McpServerTool(Name = "asi_takvimi_getir", ReadOnly = true, Destructive = false,
        Idempotent = true, OpenWorld = false, UseStructuredContent = true,
        OutputSchemaType = typeof(McpAsiTakvimiDto))]
    [Description("Yetkili hayvanın kayıtlı aşı geçmişini ve en yakın kayıtlı gelecek " +
        "dozunu okur; tahmin veya teşhis üretmez. ID ya da tam ad veriniz. Aynı " +
        "isimde birden fazla hayvan varsa ID ile seçim ister. Geçmiş sayfalanır.")]
    public async Task<CallToolResult> AsiTakvimiGetirAsync(
        [Description("Pozitif hayvan ID; ad ile birlikte verilmez."), Range(1, int.MaxValue)] int? evcilHayvanId = null,
        [Description("Erişim kapsamındaki hayvanın tam adı; ID ile birlikte verilmez.")]
        [StringLength(100)] string? hayvanAdi = null,
        [Range(1, int.MaxValue)] int page = 1, [Range(1, 100)] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        if (!McpToolResults.Izinli(actor))
            return McpToolResults.Hata(403, "Bu işlem için yetkiniz yok.");
        var errors = SaglikErisimi.Dogrula(new SayfalamaSorgusu
            { Page = page, PageSize = pageSize });
        if (evcilHayvanId.HasValue == !string.IsNullOrWhiteSpace(hayvanAdi) ||
            evcilHayvanId is <= 0 || hayvanAdi?.Length > 100)
            errors.Add(new ValidationResult("Yalnız pozitif ID veya en fazla 100 " +
                "karakterlik tam hayvan adı veriniz.", ["EvcilHayvanId", "HayvanAdi"]));
        if (errors.Count != 0) return McpToolResults.Dogrulama(errors);
        try
        {
            var result = await calendar.GetirAsync(evcilHayvanId, hayvanAdi?.Trim(),
                page, pageSize, cancellationToken);
            return result is null ? McpToolResults.Hata(404, "Kayıt bulunamadı.")
                : McpToolResults.Sonuc(result);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            logger.LogError(e, "MCP aşı sorgusu tamamlanamadı.");
            return McpToolResults.Hata(500, "İşlem tamamlanamadı.");
        }
    }
}
