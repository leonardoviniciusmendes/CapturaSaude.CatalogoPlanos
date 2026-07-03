using CapturaSaude.CatalogoPlanos.Dominio;
using Microsoft.Extensions.Configuration;
using System.Text.RegularExpressions;

namespace CapturaSaude.CatalogoPlanos.Aplicacao.Services.Geocoding
{
    public sealed class GeocodingQueryBuilder
    {
        private readonly IConfiguration _configuration;

        public GeocodingQueryBuilder(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public IEnumerable<string> MontarBuscas(RedeCredenciada rede)
        {
            var estado = rede.Estado
                ?? _configuration["Geocoding:EstadoPadrao"]
                ?? "RJ";

            var pais = _configuration["Geocoding:PaisPadrao"]
                ?? "Brasil";

            var nomeOriginal = LimparEspacos(rede.Nome);
            var nomeNormalizado = NormalizarNome(rede.Nome);

            var buscas = new List<string>();

            AdicionarBusca(buscas, nomeOriginal, rede.Bairro, rede.Cidade, estado, pais);
            AdicionarBusca(buscas, nomeNormalizado, rede.Bairro, rede.Cidade, estado, pais);

            AdicionarBusca(buscas, nomeOriginal, rede.Cidade, estado, pais);
            AdicionarBusca(buscas, nomeNormalizado, rede.Cidade, estado, pais);

            AdicionarBusca(buscas, nomeOriginal, estado, pais);
            AdicionarBusca(buscas, nomeNormalizado, estado, pais);

            return buscas
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct(StringComparer.OrdinalIgnoreCase);
        }

        public string MontarBusca(RedeCredenciada rede)
        {
            return MontarBuscas(rede).FirstOrDefault() ?? string.Empty;
        }

        private static void AdicionarBusca(List<string> buscas, params string?[] partes)
        {
            var busca = string.Join(", ", partes.Where(p => !string.IsNullOrWhiteSpace(p)));

            if (!string.IsNullOrWhiteSpace(busca))
                buscas.Add(busca);
        }

        private static string LimparEspacos(string? valor)
        {
            if (string.IsNullOrWhiteSpace(valor))
                return string.Empty;

            return Regex.Replace(valor.Trim(), @"\s+", " ");
        }

        private static string NormalizarNome(string? nome)
        {
            if (string.IsNullOrWhiteSpace(nome))
                return string.Empty;

            nome = nome.ToUpperInvariant();

            var remover = new[]
            {
                "HOSP.",
                "CLIN.",
                "LAB.",
                "S/A",
                "LTDA",
                "EIRELI",
                " EPP ",
                " ME "
            };

            foreach (var item in remover)
                nome = nome.Replace(item, " ", StringComparison.OrdinalIgnoreCase);

            return LimparEspacos(nome);
        }
    }
}