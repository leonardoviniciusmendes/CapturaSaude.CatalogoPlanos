namespace CapturaSaude.CatalogoPlanos.Aplicacao.Dtos.Redes
{
    public sealed class AtualizarRedeLocalizacaoRequest
    {
        public string? Cep { get; set; }
        public string? Endereco { get; set; }
        public string? Estado { get; set; }
        public string? Cidade { get; set; }
        public string? Bairro { get; set; }
        public string? Zona { get; set; }
        public decimal? Latitude { get; set; }
        public decimal? Longitude { get; set; }
        public string? Telefone { get; set; }
        public string? Observacao { get; set; }
        public string? Usuario { get; set; }
    }
}
