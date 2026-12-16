using Vetsystem.Models.Api;

namespace Vetsystem.Mcp.Models;

public sealed record McpHayvanAdayi(int EvcilHayvanId, string HayvanAdi);
public sealed record McpAsiTakvimiDto(string Durum, string Mesaj,
    int? EvcilHayvanId, string? HayvanAdi,
    IReadOnlyList<McpHayvanAdayi> Adaylar, int ToplamEslesen, bool DevamiVar,
    SayfalanmisSonucDto<AsiKaydiDto>? Asilar, AsiKaydiDto? EnYakinGelecekDoz,
    DateOnly Bugun);
