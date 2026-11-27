namespace Vetsystem.Models;

public class KlinikOrnekViewModel
{
    public string KlinikAdi { get; set; } = string.Empty;
    public List<OrnekHastaViewModel> Hastalar { get; set; } = new();
}
