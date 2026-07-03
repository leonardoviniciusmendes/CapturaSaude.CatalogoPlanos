using CapturaSaude.CatalogoPlanos.Dominio;

namespace CapturaSaude.CatalogoPlanos.Aplicacao.Dtos.Redes
{
    public sealed class RedeCredenciadaQuery
    {
        public string? Nome { get; set; }
        public TipoRede? Tipo { get; set; }
        public string? Estado { get; set; }
        public string? Cidade { get; set; }
        public string? Bairro { get; set; }
        public string? Zona { get; set; }
        public string? Cep { get; set; }
        public bool? PossuiCep { get; set; }
        public bool? GeocodingProcessado { get; set; }
        public bool? RevisaoManual { get; set; }
        public string? FonteGeocoding { get; set; }
        public decimal? ScoreMinimo { get; set; }
        public decimal? ScoreMaximo { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 50;
    }
}
