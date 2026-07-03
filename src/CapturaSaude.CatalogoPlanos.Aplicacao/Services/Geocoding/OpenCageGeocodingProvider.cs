using CapturaSaude.CatalogoPlanos.Aplicacao.Dtos;
using CapturaSaude.CatalogoPlanos.Dominio;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace CapturaSaude.CatalogoPlanos.Aplicacao.Services.Geocoding
{
    public sealed class OpenCageGeocodingProvider : IGeocodingProvider
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;
        private readonly GeocodingQueryBuilder _queryBuilder;
        private readonly ILogger<OpenCageGeocodingProvider> _logger;

        public OpenCageGeocodingProvider(
            HttpClient httpClient,
            IConfiguration configuration,
            GeocodingQueryBuilder queryBuilder,
            ILogger<OpenCageGeocodingProvider> logger)
        {
            _httpClient = httpClient;
            _configuration = configuration;
            _queryBuilder = queryBuilder;
            _logger = logger;
        }

        public string Nome => "OpenCage";

        public async Task<GeocodingResult?> BuscarAsync(
            RedeCredenciada rede,
            CancellationToken cancellationToken)
        {
            var apiKey = _configuration["Geocoding:OpenCage:ApiKey"];
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                _logger.LogInformation("OpenCage ignorado: API key não configurada.");
                return null;
            }

            var busca = _queryBuilder.MontarBusca(rede);
            if (string.IsNullOrWhiteSpace(busca))
                return null;

            var url = $"json?q={Uri.EscapeDataString(busca)}&key={Uri.EscapeDataString(apiKey)}&countrycode=br&limit=1&no_annotations=1";
            var response = await _httpClient.GetFromJsonAsync<OpenCageResponse>(url, cancellationToken);
            var result = response?.Results?.FirstOrDefault();

            if (result == null)
                return null;

            return new GeocodingResult(
                result.Components?.Postcode,
                result.Formatted,
                result.Components?.Suburb ?? result.Components?.Neighbourhood,
                result.Geometry?.Lat,
                result.Geometry?.Lng,
                result.Formatted,
                result.Components?.State,
                Nome,
                0m);
        }

        private sealed class OpenCageResponse
        {
            [JsonPropertyName("results")]
            public List<OpenCageResult>? Results { get; set; }
        }

        private sealed class OpenCageResult
        {
            [JsonPropertyName("formatted")]
            public string? Formatted { get; set; }

            [JsonPropertyName("geometry")]
            public OpenCageGeometry? Geometry { get; set; }

            [JsonPropertyName("components")]
            public OpenCageComponents? Components { get; set; }
        }

        private sealed class OpenCageGeometry
        {
            [JsonPropertyName("lat")]
            public decimal? Lat { get; set; }

            [JsonPropertyName("lng")]
            public decimal? Lng { get; set; }
        }

        private sealed class OpenCageComponents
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
