using CapturaSaude.CatalogoPlanos.Aplicacao.Dtos;
using CapturaSaude.CatalogoPlanos.Dominio;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.Text;

namespace CapturaSaude.CatalogoPlanos.Aplicacao.Services.Geocoding
{
    public sealed class GeocodingOrchestratorService
    {
        private static readonly TimeSpan DelayEntreProvedores = TimeSpan.FromSeconds(1);

        private readonly IReadOnlyList<IGeocodingProvider> _providers;
        private readonly IConfiguration _configuration;
        private readonly ILogger<GeocodingOrchestratorService> _logger;

        public GeocodingOrchestratorService(
            IEnumerable<IGeocodingProvider> providers,
            IConfiguration configuration,
            ILogger<GeocodingOrchestratorService> logger)
        {
            _providers = providers.ToList();
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<GeocodingResult?> BuscarAsync(
            RedeCredenciada rede,
            CancellationToken cancellationToken)
        {
            for (var i = 0; i < _providers.Count; i++)
            {
                var provider = _providers[i];

                try
                {
                    var resultado = await provider.BuscarAsync(rede, cancellationToken);
                    if (resultado != null)
                    {
                        if (!ResultadoEhDoEstadoPadrao(resultado))
                        {
                            _logger.LogInformation(
                                "Provider {Provider} ignorado para rede {RedeId}: resultado fora do estado padrão. Estado retornado: {Estado}",
                                provider.Nome,
                                rede.Id,
                                resultado.Estado);
                        }
                        else
                        {
                            var score = CalcularSimilaridadeNome(rede.Nome, resultado.NomeEncontrado ?? resultado.Endereco);
                            _logger.LogInformation(
                                "Geocoding encontrou resultado para rede {RedeId} usando {Provider}. Score: {Score}",
                                rede.Id,
                                provider.Nome,
                                score);

                            return resultado with
                            {
                                Fonte = provider.Nome,
                                ScoreConfianca = score
                            };
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Provider {Provider} falhou para rede {RedeId}", provider.Nome, rede.Id);
                }

                if (i < _providers.Count - 1)
                    await Task.Delay(DelayEntreProvedores, cancellationToken);
            }

            return null;
        }

        private bool ResultadoEhDoEstadoPadrao(GeocodingResult resultado)
        {
            var estadoPadrao = _configuration["Geocoding:EstadoPadrao"] ?? "RJ";

            if (string.IsNullOrWhiteSpace(resultado.Estado))
                return false;

            return string.Equals(resultado.Estado, estadoPadrao, StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(resultado.Estado, "Rio de Janeiro", StringComparison.OrdinalIgnoreCase);
        }

        private static decimal CalcularSimilaridadeNome(string pesquisado, string? encontrado)
        {
            if (string.IsNullOrWhiteSpace(pesquisado) || string.IsNullOrWhiteSpace(encontrado))
                return 0m;

            var a = NormalizarTexto(pesquisado);
            var b = NormalizarTexto(encontrado);

            if (b.Contains(a, StringComparison.OrdinalIgnoreCase))
                return 100m;

            var distance = LevenshteinDistance(a, b);
            var maxLength = Math.Max(a.Length, b.Length);
            if (maxLength == 0)
                return 0m;

            return Math.Round((1m - ((decimal)distance / maxLength)) * 100m, 2);
        }

        private static string NormalizarTexto(string value)
        {
            var normalized = value.ToUpperInvariant().Normalize(NormalizationForm.FormD);
            var builder = new StringBuilder(normalized.Length);

            foreach (var c in normalized)
            {
                var category = CharUnicodeInfo.GetUnicodeCategory(c);
                if (category != UnicodeCategory.NonSpacingMark && (char.IsLetterOrDigit(c) || char.IsWhiteSpace(c)))
                    builder.Append(c);
            }

            return string.Join(' ', builder.ToString().Normalize(NormalizationForm.FormC).Split(' ', StringSplitOptions.RemoveEmptyEntries));
        }

        private static int LevenshteinDistance(string source, string target)
        {
            var matrix = new int[source.Length + 1, target.Length + 1];

            for (var i = 0; i <= source.Length; i++)
                matrix[i, 0] = i;

            for (var j = 0; j <= target.Length; j++)
                matrix[0, j] = j;

            for (var i = 1; i <= source.Length; i++)
            {
                for (var j = 1; j <= target.Length; j++)
                {
                    var cost = source[i - 1] == target[j - 1] ? 0 : 1;
                    matrix[i, j] = Math.Min(
                        Math.Min(matrix[i - 1, j] + 1, matrix[i, j - 1] + 1),
                        matrix[i - 1, j - 1] + cost);
                }
            }

            return matrix[source.Length, target.Length];
        }
    }
}
