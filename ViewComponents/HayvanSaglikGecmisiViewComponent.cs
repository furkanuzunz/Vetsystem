using Microsoft.AspNetCore.Mvc;
using Vetsystem.Services;

namespace Vetsystem.ViewComponents;

public class HayvanSaglikGecmisiViewComponent(IKlinikHastaService hastalar)
    : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync(int evcilHayvanId)
    {
        var ozet = await hastalar.HayvanOzetiGetirAsync(evcilHayvanId,
            HttpContext.RequestAborted);
        return ozet is null ? Content(string.Empty) : View(ozet);
    }
}
