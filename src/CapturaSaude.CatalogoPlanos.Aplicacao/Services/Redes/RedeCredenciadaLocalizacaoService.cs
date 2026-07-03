using CapturaSaude.CatalogoPlanos.Aplicacao.Dtos.Redes;
using CapturaSaude.CatalogoPlanos.Dominio;
using CapturaSaude.CatalogoPlanos.Infra.Data;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;

namespace CapturaSaude.CatalogoPlanos.Aplicacao.Services.Redes
{
    public sealed class RedeCredenciadaLocalizacaoService
    {
        private readonly AppDbContext _db;
        private readonly RedeHistoricoService _historicoService;

        public RedeCredenciadaLocalizacaoService(
            AppDbContext db,
            RedeHistoricoService historicoService)
        {
            _db = db;
            _historicoService = historicoService;
        }

        public async Task<(bool Sucesso, string? Erro)> AtualizarAsync(
            Guid id,
            AtualizarRedeLocalizacaoRequest request,
            CancellationToken cancellationToken)
        {
            var erro = Validar(request);
            if (erro != null)
                return (false, erro);

            var rede = await _db.Redes.FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
            if (rede == null)
                return (false, "Rede credenciada não encontrada.");

            var anteriores = RedeHistoricoService.CapturarValores(rede);

            rede.Cep = NormalizeCep(request.Cep);
            rede.Endereco = request.Endereco;
            rede.Estado = request.Estado;
            rede.Cidade = request.Cidade;
            rede.Bairro = request.Bairro;
            rede.Zona = request.Zona;
            rede.Latitude = request.Latitude;
            rede.Longitude = request.Longitude;
            rede.Telefone = request.Telefone;
            rede.FonteGeocoding = "Manual";
            rede.RevisaoManual = false;
            rede.GeocodingProcessado = true;
            rede.GeocodingErro = null;
            rede.DataGeocoding = DateTime.UtcNow;

            _historicoService.RegistrarAlteracoes(
                rede,
                anteriores,
                "Manual",
                request.Usuario,
                request.Observacao);

            await _db.SaveChangesAsync(cancellationToken);
            return (true, null);
        }

        private static string? Validar(AtualizarRedeLocalizacaoRequest request)
        {
            if (!string.IsNullOrWhiteSpace(request.Cep) &&
                !Regex.IsMatch(request.Cep, @"^\d{5}-?\d{3}$"))
            {
                return "CEP deve conter somente números ou estar no formato 00000-000.";
            }

            if (request.Latitude.HasValue && (request.Latitude < -90 || request.Latitude > 90))
                return "Latitude deve estar entre -90 e 90.";

            if (request.Longitude.HasValue && (request.Longitude < -180 || request.Longitude > 180))
                return "Longitude deve estar entre -180 e 180.";

            return null;
        }

        private static string? NormalizeCep(string? cep)
        {
            if (string.IsNullOrWhiteSpace(cep))
                return null;

            var digits = new string(cep.Where(char.IsDigit).ToArray());
            return digits.Length == 8 ? $"{digits[..5]}-{digits[5..]}" : cep;
        }
    }
}
