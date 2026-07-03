using CapturaSaude.CatalogoPlanos.Aplicacao.Dtos;
using CapturaSaude.CatalogoPlanos.Dominio;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace CapturaSaude.CatalogoPlanos.Aplicacao.Services.Geocoding
{
    public sealed class MapsCoGeocodingProvider : IGeocodingProvider
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;
        private readonly GeocodingQueryBuilder _queryBuilder;
        private readonly ILogger<MapsCoGeocodingProvider> _logger;

        public MapsCoGeocodingProvider(
            HttpClient httpClient,
            IConfiguration configuration,
            GeocodingQueryBuilder queryBuilder,
            ILogger<MapsCoGeocodingProvider> logger)
        {
            _httpClient = httpClient;
            _configuration = configuration;
            _queryBuilder = queryBuilder;
            _logger = logger;
        }

        public string Nome => "MapsCo";

        public async Task<GeocodingResult?> BuscarAsync(
            RedeCredenciada rede,
            CancellationToken cancellationToken)
        {
            var apiKey = _configuration["Geocoding:MapsCo:ApiKey"];
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                _logger.LogInformation("Maps.co ignorado: API key não configurada.");
                return null;
            }

            var busca = _queryBuilder.MontarBusca(rede);
            if (string.IsNullOrWhiteSpace(busca))
                return null;

            var url = $"search?q={Uri.EscapeDataString(busca)}&api_key={Uri.EscapeDataString(apiKey)}";
            var responses = await _httpClient.GetFromJsonAsync<List<MapsCoResponse>>(url, cancellationToken);
            var response = responses?.FirstOrDefault();

            if (response == null)
                return null;

            return new GeocodingResult(
                response.Address?.Postcode,
                response.DisplayName,
                response.Address?.Suburb ?? response.Address?.Neighbourhood,
                TryParseDecimal(response.Lat),
                TryParseDecimal(response.Lon),
                response.DisplayName,
                response.Address?.State,
                Nome,
                0m);
        }

        private static decimal? TryParseDecimal(string? value)
        {
            return decimal.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed)
                ? parsed
                : null;
        }

        private sealed class MapsCoResponse
        {
            [JsonPropertyName("display_name")]
            public string? DisplayName { get; set; }

            [JsonPropertyName("lat")]
            public string? Lat { get; set; }

            [JsonPropertyName("lon")]
            public string? Lon { get; set; }

            [JsonPropertyName("address")]
            public MapsCoAddress? Address { get; set; }
        }

        private sealed class MapsCoAddress
        {
            [JsonPropertyName("postcode")]
            public string? Postcode { get; set; }

            [JsonPropertyName("suburb")]
            public string? Suburb { get; set; }

            [JsonPropertyName("neighbourhood")]
            public string? Neighbourhood { get; set; }

            [JsonPropertyName("state")]
            public string? State { get; set; }
        }
    }
}
