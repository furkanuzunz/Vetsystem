namespace Vetsystem.Models;

public class AnaSayfaViewModel
{
    public string Baslik { get; set; } = string.Empty;
    public string Aciklama { get; set; } = string.Empty;
    public List<TanitimAlaniViewModel> TanitimAlanlari { get; set; } = new();
}
