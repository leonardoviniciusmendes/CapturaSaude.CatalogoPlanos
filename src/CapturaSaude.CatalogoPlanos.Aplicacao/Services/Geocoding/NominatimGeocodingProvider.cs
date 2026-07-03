using CapturaSaude.CatalogoPlanos.Aplicacao.Dtos;
using CapturaSaude.CatalogoPlanos.Dominio;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.Net.Http.Json;

namespace CapturaSaude.CatalogoPlanos.Aplicacao.Services.Geocoding
{
    public sealed class NominatimGeocodingProvider : IGeocodingProvider
    {
        private readonly HttpClient _httpClient;
        private readonly GeocodingQueryBuilder _queryBuilder;
        private readonly ILogger<NominatimGeocodingProvider> _logger;

        public NominatimGeocodingProvider(
            HttpClient httpClient,
            GeocodingQueryBuilder queryBuilder,
            ILogger<NominatimGeocodingProvider> logger)
        {
            _httpClient = httpClient;
            _queryBuilder = queryBuilder;
            _logger = logger;
        }

        public string Nome => "Nominatim";

        public async Task<GeocodingResult?> BuscarAsync(
            RedeCredenciada rede,
            CancellationToken cancellationToken)
        {
            var busca = _queryBuilder.MontarBusca(rede);
            if (string.IsNullOrWhiteSpace(busca))
                return null;

            var url = $"search?format=jsonv2&addressdetails=1&limit=1&countrycodes=br&q={Uri.EscapeDataString(busca)}";
            var responses = await _httpClient.GetFromJsonAsync<List<NominatimResponse>>(url, cancellationToken);
            var response = responses?.FirstOrDefault();

            if (response == null)
                return null;

            var endereco = BuildEndereco(response);
            var bairro = response.Address?.Suburb
                ?? response.Address?.Neighbourhood
                ?? response.Address?.CityDistrict;

            _logger.LogInformation("Nominatim encontrou endereço para rede {RedeId}: {Endereco}", rede.Id, endereco);

            return new GeocodingResult(
                NormalizeCep(response.Address?.Postcode),
                endereco,
                bairro,
                TryParseDecimal(response.Lat),
                TryParseDecimal(response.Lon),
                response.DisplayName,
                response.Address?.State,
                Nome,
                0m);
        }

        private static string? BuildEndereco(NominatimResponse response)
        {
            var road = response.Address?.Road;
            var number = response.Address?.HouseNumber;

            if (!string.IsNullOrWhiteSpace(road) && !string.IsNullOrWhiteSpace(number))
                return $"{road}, {number}";

            if (!string.IsNullOrWhiteSpace(road))
                return road;

            return response.DisplayName;
        }

        private static decimal? TryParseDecimal(string? value)
        {
            return decimal.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed)
                ? parsed
                : null;
        }

        private static string? NormalizeCep(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }
    }
}
