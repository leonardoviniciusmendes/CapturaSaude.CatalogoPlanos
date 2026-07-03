using CapturaSaude.CatalogoPlanos.Aplicacao.Dtos;
using CapturaSaude.CatalogoPlanos.Dominio;

namespace CapturaSaude.CatalogoPlanos.Aplicacao.Services.Geocoding
{
    public interface IGeocodingProvider
    {
        string Nome { get; }

        Task<GeocodingResult?> BuscarAsync(
            RedeCredenciada rede,
            CancellationToken cancellationToken);
    }
}
