namespace Vetsystem.Models.Api;

public sealed record AntiforgeryDto(string Token, string HeaderName);
