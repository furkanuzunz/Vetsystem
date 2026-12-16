namespace Vetsystem.Api;

// MVC hata sayfası korunur; API hataları yalnız güvenli JSON döndürür.
public sealed class ApiProblemMiddleware(RequestDelegate next,
    ILogger<ApiProblemMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        if (!context.Request.Path.StartsWithSegments("/api"))
        {
            await next(context);
            return;
        }
        context.Response.Headers.CacheControl = "no-store";
        try
        {
            await next(context);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception error) when (!context.Response.HasStarted)
        {
            logger.LogError(error, "API isteği tamamlanamadı. TraceId: {TraceId}",
                context.TraceIdentifier);
            context.Response.Clear();
            context.Response.Headers.CacheControl = "no-store";
            await Results.Problem(statusCode: StatusCodes.Status500InternalServerError,
                title: "İstek tamamlanamadı.",
                detail: "Beklenmeyen bir hata oluştu.").ExecuteAsync(context);
            return;
        }
        if (context.Response.StatusCode >= 400 && !context.Response.HasStarted &&
            string.IsNullOrEmpty(context.Response.ContentType))
        {
            var title = context.Response.StatusCode switch
            {
                400 => "Geçersiz istek.",
                401 => "Oturum açmanız gerekiyor.",
                403 => "Bu işlem için yetkiniz yok.",
                404 => "Kayıt bulunamadı.",
                405 => "HTTP metodu desteklenmiyor.",
                409 => "İşlem mevcut kayıt durumuyla çelişiyor.",
                415 => "JSON içerik türü gereklidir.",
                _ => "İstek tamamlanamadı."
            };
            await Results.Problem(statusCode: context.Response.StatusCode,
                title: title).ExecuteAsync(context);
        }
    }
}
