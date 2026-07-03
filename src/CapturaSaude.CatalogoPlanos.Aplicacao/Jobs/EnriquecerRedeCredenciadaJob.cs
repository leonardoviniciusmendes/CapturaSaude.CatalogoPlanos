using CapturaSaude.CatalogoPlanos.Aplicacao.Services.Geocoding;
using CapturaSaude.CatalogoPlanos.Aplicacao.Services.Redes;
using CapturaSaude.CatalogoPlanos.Dominio;
using CapturaSaude.CatalogoPlanos.Infra.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CapturaSaude.CatalogoPlanos.Aplicacao.Jobs
{
    public sealed class EnriquecerRedeCredenciadaJob
    {
        private const int TamanhoLote = 50;
        private const decimal ScoreMinimoAtualizacaoAutomatica = 85m;
        private const decimal ScoreMinimoSalvarComRevisao = 60m;
        private static readonly TimeSpan DelayEntreChamadas = TimeSpan.FromSeconds(1);

        private readonly AppDbContext _db;
        private readonly GeocodingOrchestratorService _geocodingOrchestrator;
        private readonly GeocodingQueryBuilder _queryBuilder;
        private readonly RedeHistoricoService _historicoService;
        private readonly ILogger<EnriquecerRedeCredenciadaJob> _logger;

        public EnriquecerRedeCredenciadaJob(
            AppDbContext db,
            GeocodingOrchestratorService geocodingOrchestrator,
            GeocodingQueryBuilder queryBuilder,
            RedeHistoricoService historicoService,
            ILogger<EnriquecerRedeCredenciadaJob> logger)
        {
            _db = db;
            _geocodingOrchestrator = geocodingOrchestrator;
            _queryBuilder = queryBuilder;
            _historicoService = historicoService;
            _logger = logger;
        }

        public async Task<EnriquecerRedeCredenciadaJobResult> ExecutarAsync(CancellationToken cancellationToken)
        {
            var redes = await _db.Redes
                .Where(r => (r.Cep == null || r.Cep == string.Empty) && !r.GeocodingProcessado)
                .OrderBy(r => r.Id)
                .Take(TamanhoLote)
                .ToListAsync(cancellationToken);

            var processadas = 0;
            var sucesso = 0;
            var revisaoManual = 0;
            var falha = 0;

            _logger.LogInformation("Iniciando enriquecimento de redes credenciadas. Quantidade selecionada: {Quantidade}", redes.Count);

            foreach (var rede in redes)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var anteriores = RedeHistoricoService.CapturarValores(rede);

                try
                {
                    processadas++;

                    var busca = _queryBuilder.MontarBusca(rede);
                    if (string.IsNullOrWhiteSpace(busca))
                    {
                        MarcarRevisaoManual(rede, "Dados insuficientes para montar busca.");
                        _historicoService.RegistrarAlteracoes(rede, anteriores, "JobGeocoding", null, "Dados insuficientes para montar busca.");
                        revisaoManual++;
                        await _db.SaveChangesAsync(cancellationToken);
                        continue;
                    }

                    var resultado = await _geocodingOrchestrator.BuscarAsync(rede, cancellationToken);

                    if (resultado == null)
                    {
                        MarcarRevisaoManual(rede, $"Endereço não encontrado por nenhum provedor para busca: {busca}");
                        _historicoService.RegistrarAlteracoes(rede, anteriores, "JobGeocoding", null, "Endereço não encontrado por nenhum provedor.");
                        revisaoManual++;
                        falha++;
                        _logger.LogWarning("Geocoding não encontrou rede {RedeId}. Busca: {Busca}", rede.Id, busca);
                    }
                    else
                    {
                        rede.FonteGeocoding = resultado.Fonte;
                        rede.ScoreGeocoding = resultado.ScoreConfianca;
                        rede.DataGeocoding = DateTime.UtcNow;

                        if (resultado.ScoreConfianca < ScoreMinimoSalvarComRevisao)
                        {
                            rede.GeocodingProcessado = true;
                            rede.RevisaoManual = true;
                            rede.GeocodingErro = $"Resultado com baixa confiança ({resultado.ScoreConfianca}) pela fonte {resultado.Fonte}. Dados de endereço não atualizados.";
                            _historicoService.RegistrarAlteracoes(rede, anteriores, "JobGeocoding", null, "Resultado com baixa confiança; dados de endereço não atualizados.");
                            revisaoManual++;
                            falha++;

                            _logger.LogWarning(
                                "Rede {RedeId} teve resultado descartado por baixa confiança. Fonte: {Fonte}; Score: {Score}",
                                rede.Id,
                                resultado.Fonte,
                                resultado.ScoreConfianca);

                            await _db.SaveChangesAsync(cancellationToken);
                            await Task.Delay(DelayEntreChamadas, cancellationToken);
                            continue;
                        }

                        if (string.IsNullOrWhiteSpace(rede.Cep))
                            rede.Cep = resultado.Cep;

                        rede.Endereco = resultado.Endereco;
                        rede.Latitude = resultado.Latitude;
                        rede.Longitude = resultado.Longitude;

                        if (string.IsNullOrWhiteSpace(rede.Bairro))
                            rede.Bairro = resultado.Bairro;

                        rede.GeocodingProcessado = true;
                        rede.GeocodingErro = null;
                        rede.RevisaoManual = resultado.ScoreConfianca < ScoreMinimoAtualizacaoAutomatica;
                        _historicoService.RegistrarAlteracoes(rede, anteriores, "JobGeocoding", null, null);

                        if (rede.RevisaoManual)
                            revisaoManual++;
                        else
                            sucesso++;

                        _logger.LogInformation(
                            "Rede {RedeId} enriquecida via {Fonte}. Score: {Score}; RevisaoManual: {RevisaoManual}; CEP: {Cep}",
                            rede.Id,
                            rede.FonteGeocoding,
                            rede.ScoreGeocoding,
                            rede.RevisaoManual,
                            rede.Cep);
                    }

                    await _db.SaveChangesAsync(cancellationToken);
                }
                catch (Exception ex)
                {
                    falha++;
                    revisaoManual++;
                    MarcarRevisaoManual(rede, ex.Message);
                    _historicoService.RegistrarAlteracoes(rede, anteriores, "JobGeocoding", null, ex.Message);
                    await _db.SaveChangesAsync(CancellationToken.None);
                    _logger.LogError(ex, "Falha ao enriquecer rede {RedeId}", rede.Id);
                }

                await Task.Delay(DelayEntreChamadas, cancellationToken);
            }

            _logger.LogInformation(
                "Enriquecimento finalizado. Processadas: {Processadas}; Sucesso: {Sucesso}; RevisaoManual: {RevisaoManual}; Falha: {Falha}",
                processadas,
                sucesso,
                revisaoManual,
                falha);

            return new EnriquecerRedeCredenciadaJobResult(processadas, sucesso, revisaoManual, falha);
        }

        private static void MarcarRevisaoManual(RedeCredenciada rede, string erro)
        {
            rede.GeocodingProcessado = true;
            rede.GeocodingErro = erro;
            rede.RevisaoManual = true;
            rede.DataGeocoding = DateTime.UtcNow;
        }
    }

    public sealed record EnriquecerRedeCredenciadaJobResult(
        int Processadas,
        int Sucesso,
        int RevisaoManual,
        int Falha);
}
