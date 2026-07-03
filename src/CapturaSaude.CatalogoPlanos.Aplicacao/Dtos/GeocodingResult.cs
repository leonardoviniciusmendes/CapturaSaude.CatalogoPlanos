namespace CapturaSaude.CatalogoPlanos.Aplicacao.Dtos
{
    public sealed record GeocodingResult(
        string? Cep,
        string? Endereco,
        string? Bairro,
        decimal? Latitude,
        decimal? Longitude,
        string? NomeEncontrado,
        string? Estado,
        string Fonte,
        decimal ScoreConfianca);
}
