using System.Text.Json.Serialization;

namespace CapturaSaude.CatalogoPlanos.Aplicacao.Dtos
{
    public sealed class NominatimAddress
    {
        [JsonPropertyName("postcode")]
        public string? Postcode { get; set; }

        [JsonPropertyName("road")]
        public string? Road { get; set; }

        [JsonPropertyName("house_number")]
        public string? HouseNumber { get; set; }

        [JsonPropertyName("suburb")]
        public string? Suburb { get; set; }

        [JsonPropertyName("neighbourhood")]
        public string? Neighbourhood { get; set; }

        [JsonPropertyName("city_district")]
        public string? CityDistrict { get; set; }

        [JsonPropertyName("city")]
        public string? City { get; set; }

        [JsonPropertyName("town")]
        public string? Town { get; set; }

        [JsonPropertyName("state")]
        public string? State { get; set; }
    }
}
