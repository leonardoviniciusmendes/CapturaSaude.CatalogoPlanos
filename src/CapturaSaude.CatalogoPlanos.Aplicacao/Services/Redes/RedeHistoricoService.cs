using CapturaSaude.CatalogoPlanos.Dominio;
using CapturaSaude.CatalogoPlanos.Infra.Data;
using System.Globalization;

namespace CapturaSaude.CatalogoPlanos.Aplicacao.Services.Redes
{
    public sealed class RedeHistoricoService
    {
        private static readonly string[] CamposMonitorados =
        {
            nameof(RedeCredenciada.Cep),
            nameof(RedeCredenciada.Endereco),
            nameof(RedeCredenciada.Estado),
            nameof(RedeCredenciada.Cidade),
            nameof(RedeCredenciada.Bairro),
            nameof(RedeCredenciada.Zona),
            nameof(RedeCredenciada.Latitude),
            nameof(RedeCredenciada.Longitude),
            nameof(RedeCredenciada.Telefone),
            nameof(RedeCredenciada.FonteGeocoding),
            nameof(RedeCredenciada.ScoreGeocoding),
            nameof(RedeCredenciada.RevisaoManual)
        };

        private readonly AppDbContext _db;

        public RedeHistoricoService(AppDbContext db)
        {
            _db = db;
        }

        public static Dictionary<string, string?> CapturarValores(RedeCredenciada rede)
        {
            return CamposMonitorados.ToDictionary(c => c, c => GetValor(rede, c));
        }

        public void RegistrarAlteracoes(
            RedeCredenciada rede,
            IReadOnlyDictionary<string, string?> valoresAnteriores,
            string origemAlteracao,
            string? usuario,
            string? observacao)
        {
            foreach (var campo in CamposMonitorados)
            {
                valoresAnteriores.TryGetValue(campo, out var anterior);
                var novo = GetValor(rede, campo);

                if (string.Equals(anterior, novo, StringComparison.Ordinal))
                    continue;

                _db.RedeAlteracaoHistoricos.Add(new RedeAlteracaoHistorico
                {
                    RedeCredenciadaId = rede.Id,
                    Campo = campo,
                    ValorAnterior = anterior,
                    ValorNovo = novo,
                    OrigemAlteracao = origemAlteracao,
                    Usuario = usuario,
                    Observacao = observacao
                });
            }
        }

        private static string? GetValor(RedeCredenciada rede, string campo)
        {
            return campo switch
            {
                nameof(RedeCredenciada.Cep) => rede.Cep,
                nameof(RedeCredenciada.Endereco) => rede.Endereco,
                nameof(RedeCredenciada.Estado) => rede.Estado,
                nameof(RedeCredenciada.Cidade) => rede.Cidade,
                nameof(RedeCredenciada.Bairro) => rede.Bairro,
                nameof(RedeCredenciada.Zona) => rede.Zona,
                nameof(RedeCredenciada.Latitude) => rede.Latitude?.ToString(CultureInfo.InvariantCulture),
                nameof(RedeCredenciada.Longitude) => rede.Longitude?.ToString(CultureInfo.InvariantCulture),
                nameof(RedeCredenciada.Telefone) => rede.Telefone,
                nameof(RedeCredenciada.FonteGeocoding) => rede.FonteGeocoding,
                nameof(RedeCredenciada.ScoreGeocoding) => rede.ScoreGeocoding?.ToString(CultureInfo.InvariantCulture),
                nameof(RedeCredenciada.RevisaoManual) => rede.RevisaoManual.ToString(CultureInfo.InvariantCulture),
                _ => null
            };
        }
    }
}
