using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Vetsystem.Models.InputModels;

namespace Vetsystem.Models;

public record AsiKaydiListeViewModel(
    int? EvcilHayvanId, bool EskiTarihten, bool Yaklasanlar,
    SaglikFormSecenekleri Secenekler,
    IReadOnlyList<AsiKaydiGorunumu> Kayitlar);

public record MuayeneKaydiListeViewModel(
    int? EvcilHayvanId, int? VeterinerId, bool EskiTarihten,
    SaglikFormSecenekleri Secenekler,
    IReadOnlyList<MuayeneKaydiGorunumu> Kayitlar);

public class AsiKaydiFormViewModel : AsiKaydiInputModel
{
    [BindNever, ValidateNever]
    public SaglikFormSecenekleri Secenekler { get; set; } = new([], [], []);
    [BindNever, ValidateNever]
    public AsiKaydiGorunumu? Kayit { get; set; }
    [BindNever, ValidateNever]
    public DateOnly Bugun { get; set; }
}

public class MuayeneKaydiFormViewModel : MuayeneKaydiInputModel
{
    [BindNever, ValidateNever]
    public SaglikFormSecenekleri Secenekler { get; set; } = new([], [], []);
    [BindNever, ValidateNever]
    public MuayeneKaydiGorunumu? Kayit { get; set; }
    [BindNever, ValidateNever]
    public DateOnly Bugun { get; set; }
}

public class KlinikHastaFormViewModel : KlinikHastaInputModel
{
    [BindNever, ValidateNever]
    public SaglikFormSecenekleri Secenekler { get; set; } = new([], [], []);
}

public record KlinikHastaListeViewModel(
    int? EvcilHayvanId, IReadOnlyList<KlinikHastaSatiri> Kayitlar);
