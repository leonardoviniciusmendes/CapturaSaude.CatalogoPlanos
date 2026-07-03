using CapturaSaude.CatalogoPlanos.Aplicacao.Jobs;
using Hangfire;

namespace CapturaSaude.CatalogoPlanos.Api.Services;

public sealed class HangfireJobScheduler
{
    private const string EnriquecerRedesCepJobId = "enriquecer-redes-cep";
    private const int IntervaloPadraoMinutos = 30;

    private readonly IRecurringJobManager _recurringJobManager;
    private readonly IConfiguration _configuration;
    private readonly EnriquecerRedeCredenciadaJob _enriquecerRedeCredenciadaJob;
    private readonly ILogger<HangfireJobScheduler> _logger;

    public HangfireJobScheduler(
        IRecurringJobManager recurringJobManager,
        IConfiguration configuration,
        EnriquecerRedeCredenciadaJob enriquecerRedeCredenciadaJob,
        ILogger<HangfireJobScheduler> logger)
    {
        _recurringJobManager = recurringJobManager;
        _configuration = configuration;
        _enriquecerRedeCredenciadaJob = enriquecerRedeCredenciadaJob;
        _logger = logger;
    }

    public void RegistrarJobs()
    {
        var intervaloMinutos = ObterIntervaloMinutos();
        var cron = Cron.MinuteInterval(intervaloMinutos);

        _recurringJobManager.AddOrUpdate<HangfireJobScheduler>(
            EnriquecerRedesCepJobId,
            scheduler => scheduler.ExecutarEnriquecimentoRedesCepAsync(),
            cron);

        _logger.LogInformation(
            "Job recorrente {JobId} registrado no Hangfire. Intervalo: {IntervaloMinutos} minutos",
            EnriquecerRedesCepJobId,
            intervaloMinutos);
    }

    [DisableConcurrentExecution(timeoutInSeconds: 60 * 60)]
    public async Task ExecutarEnriquecimentoRedesCepAsync()
    {
        _logger.LogInformation("Hangfire iniciou o job de enriquecimento de CEP das redes credenciadas.");

        try
        {
            var resultado = await _enriquecerRedeCredenciadaJob.ExecutarAsync(CancellationToken.None);

            _logger.LogInformation(
                "Hangfire finalizou o job de enriquecimento de CEP. Processadas: {Processadas}; Sucesso: {Sucesso}; RevisaoManual: {RevisaoManual}; Falha: {Falha}",
                resultado.Processadas,
                resultado.Sucesso,
                resultado.RevisaoManual,
                resultado.Falha);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Hangfire falhou ao executar o job de enriquecimento de CEP das redes credenciadas.");
            throw;
        }
    }

    private int ObterIntervaloMinutos()
    {
        var intervalo = _configuration.GetValue<int?>("Jobs:EnriquecerRedesCep:IntervaloMinutos")
            ?? IntervaloPadraoMinutos;

        return intervalo <= 0 ? IntervaloPadraoMinutos : intervalo;
    }
}
