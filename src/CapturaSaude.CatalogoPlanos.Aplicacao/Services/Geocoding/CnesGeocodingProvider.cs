using CapturaSaude.CatalogoPlanos.Aplicacao.Dtos;
using CapturaSaude.CatalogoPlanos.Dominio;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace CapturaSaude.CatalogoPlanos.Aplicacao.Services.Geocoding
{
    public sealed class CnesGeocodingProvider : IGeocodingProvider
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;
        private readonly GeocodingQueryBuilder _queryBuilder;
        private readonly ILogger<CnesGeocodingProvider> _logger;

        public CnesGeocodingProvider(
            HttpClient httpClient,
            IConfiguration configuration,
            GeocodingQueryBuilder queryBuilder,
            ILogger<CnesGeocodingProvider> logger)
        {
            _httpClient = httpClient;
            _configuration = configuration;
            _queryBuilder = queryBuilder;
            _logger = logger;
        }

        public string Nome => "CNES";

        public async Task<GeocodingResult?> BuscarAsync(
            RedeCredenciada rede,
            CancellationToken cancellationToken)
        {
            var enabledText = _configuration["Geocoding:Cnes:Enabled"];
            var enabled = !bool.TryParse(enabledText, out var parsedEnabled) || parsedEnabled;
            if (!enabled)
                return null;

            var endpoint = _configuration["Geocoding:Cnes:SearchEndpoint"];
            if (string.IsNullOrWhiteSpace(endpoint))
            {
                _logger.LogInformation("CNES ignorado: fonte local/endpoint não configurado em Geocoding:Cnes:SearchEndpoint.");
                return null;
            }

            var busca = _queryBuilder.MontarBusca(rede);
            if (string.IsNullOrWhiteSpace(busca))
                return null;

            var separator = endpoint.Contains('?') ? "&" : "?";
            var url = $"{endpoint}{separator}q={Uri.EscapeDataString(busca)}";
            var responses = await _httpClient.GetFromJsonAsync<List<CnesResponse>>(url, cancellationToken);
            var response = responses?.FirstOrDefault();

            if (response == null)
                return null;

            return new GeocodingResult(
                response.Cep,
                response.Endereco,
                response.Bairro,
                TryParseDecimal(response.Latitude),
                TryParseDecimal(response.Longitude),
                response.Nome,
                response.Estado ?? response.Uf,
                Nome,
                0m);
        }

        private static decimal? TryParseDecimal(string? value)
        {
            return decimal.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed)
                ? parsed
                : null;
        }

        private sealed class CnesResponse
        {
            [JsonPropertyName("cep")]
            public string? Cep { get; set; }

            [JsonPropertyName("nome")]
            public string? Nome { get; set; }

            [JsonPropertyName("endereco")]
            public string? Endereco { get; set; }

            [JsonPropertyName("bairro")]
            public string? Bairro { get; set; }

            [JsonPropertyName("latitude")]
            public string? Latitude { get; set; }

            [JsonPropertyName("longitude")]
            public string? Longitude { get; set; }

            [JsonPropertyName("estado")]
            public string? Estado { get; set; }

            [JsonPropertyName("uf")]
            public string? Uf { get; set; }
        }
    }
}
