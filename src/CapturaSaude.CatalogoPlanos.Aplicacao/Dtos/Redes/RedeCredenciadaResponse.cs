using CapturaSaude.CatalogoPlanos.Dominio;

namespace CapturaSaude.CatalogoPlanos.Aplicacao.Dtos.Redes
{
    public sealed record RedeCredenciadaResponse(
        Guid Id,
        string Nome,
        TipoRede Tipo,
        string? Estado,
        string? Cidade,
        string? Bairro,
        string? Zona,
        string? Cep,
        string? Endereco,
        decimal? Latitude,
        decimal? Longitude,
        string? Telefone,
        string? Atendimento,
        int? CodigoExterno,
        string? FonteGeocoding,
        decimal? ScoreGeocoding,
        bool RevisaoManual,
        bool GeocodingProcessado,
        string? GeocodingErro,
        DateTime? DataGeocoding);
}
