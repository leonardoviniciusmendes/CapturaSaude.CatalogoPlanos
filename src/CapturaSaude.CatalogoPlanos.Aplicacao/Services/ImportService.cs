using CapturaSaude.CatalogoPlanos.Aplicacao.Services.Importacao;
using CapturaSaude.CatalogoPlanos.Dominio;
using CapturaSaude.CatalogoPlanos.Infra.Data;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace CapturaSaude.CatalogoPlanos.Aplicacao.Services
{
    public class ImportService
    {
        private readonly AppDbContext _db;
        private readonly IHttpClientFactory _http;

        public ImportService(AppDbContext db, IHttpClientFactory http)
        {
            _db = db;
            _http = http;
        }

        public async Task<ImportacaoSimulacao> CreateImportAsync(string url)
        {
            var token = ImportJsonHelper.ExtractToken(url);
            var importacao = new ImportacaoSimulacao { Url = url, Token = token };
            _db.Importacoes.Add(importacao);
            await _db.SaveChangesAsync();
            return importacao;
        }

        public async Task ProcessPendingAsync(CancellationToken cancellationToken = default)
        {
            var pendentes = await _db.Importacoes
                .Where(i => i.Status == StatusImportacao.Pendente)
                .ToListAsync(cancellationToken);

            foreach (var imp in pendentes)
            {
                try
                {
                    imp.Status = StatusImportacao.Processando;
                    await _db.SaveChangesAsync(cancellationToken);

                    await ProcessImportAsync(imp, cancellationToken);

                    imp.Status = StatusImportacao.Processado;
                    await _db.SaveChangesAsync(cancellationToken);
                }
                catch (Exception ex)
                {
                    imp.Status = StatusImportacao.Erro;
                    imp.MensagemErro = ex.Message;
                    _db.Importacoes.Update(imp);
                    _db.Logs.Add(new LogImportacao { ImportacaoSimulacaoId = imp.Id, Mensagem = ex.ToString() });
                    await _db.SaveChangesAsync(cancellationToken);
                }
            }
        }

        private async Task ProcessImportAsync(ImportacaoSimulacao imp, CancellationToken cancellationToken)
        {
            var token = imp.Token;
            var client = _http.CreateClient("simulador");
            var mainUrl = $"https://app.simuladoronline.com/api/pub/simulador/simulacao/view/{token}";
            var res = await client.GetAsync(mainUrl, cancellationToken);
            res.EnsureSuccessStatusCode();

            using var st = await res.Content.ReadAsStreamAsync(cancellationToken);
            using var doc = await JsonDocument.ParseAsync(st, cancellationToken: cancellationToken);
            var root = doc.RootElement;

            var simulacaoId = ImportJsonHelper.TryGetInt(root, "id");
            var modalidade = ImportJsonHelper.TryGetString(root, "modalidade_nome")
                ?? ImportJsonHelper.TryGetString(root, "modalidadeDescricao");
            var tipoPlano = ImportJsonHelper.MapTipoPlano(modalidade, ImportJsonHelper.TryGetBool(root, "adesao"));

            var adesao = await new AdesaoImportMapper(_db).MapAsync(root, modalidade, cancellationToken);
            var operadora = new Operadora
            {
                ImportacaoSimulacaoId = imp.Id,
                Nome = ExtractOperadoraNome(root),
                Modalidade = modalidade,
                Corretor = ExtractCorretor(root),
                Administradora = adesao.Administradora,
                Entidade = adesao.Entidade,
                Profissao = adesao.Profissao
            };

            _db.Operadoras.Add(operadora);
            await _db.SaveChangesAsync(cancellationToken);

            var planosPorIdExterno = new Dictionary<int, PlanoSaude>();
            var planosPorChave = new Dictionary<string, PlanoSaude>(StringComparer.OrdinalIgnoreCase);
            var faixasAdicionadas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var informacoesAdicionadas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var planoMapper = new PlanoImportMapper(_db);
            var informacaoMapper = new PlanoInformacaoImportMapper(_db);

            if (root.TryGetProperty("itens", out var itensEl) && itensEl.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in itensEl.EnumerateArray())
                {
                    if (!item.TryGetProperty("planos", out var planosEl) || planosEl.ValueKind != JsonValueKind.Array)
                        continue;

                    var planosDoItem = planoMapper.MapPlanosDoItem(
                        operadora.Id,
                        tipoPlano,
                        planosPorIdExterno,
                        planosPorChave,
                        planosEl);

                    var colunasPreco = planoMapper.MapTabelasDoItem(
                        operadora.Id,
                        tipoPlano,
                        planosPorIdExterno,
                        planosPorChave,
                        item,
                        planosDoItem);

                    planoMapper.MapFaixasDoItem(colunasPreco, item, faixasAdicionadas);
                    informacaoMapper.MapInformacoesDoItem(planosDoItem.Distinct().ToList(), item, informacoesAdicionadas);
                }
            }

            await _db.SaveChangesAsync(cancellationToken);
            await ImportarRedesAsync(client, token, imp.Id, simulacaoId, planosPorIdExterno, cancellationToken);
        }

        private async Task ImportarRedesAsync(
            HttpClient client,
            string token,
            Guid importacaoId,
            int? simulacaoId,
            Dictionary<int, PlanoSaude> planosPorIdExterno,
            CancellationToken cancellationToken)
        {
            if (!simulacaoId.HasValue || planosPorIdExterno.Count == 0)
                return;

            var redeMapper = new RedeCredenciadaImportMapper(_db);

            foreach (var plano in planosPorIdExterno.Values)
            {
                if (!plano.CodigoExterno.HasValue)
                    continue;

                var redeUrl = $"https://app.simuladoronline.com/api/pub/simulador/simulacao/view/{token}/rede/{plano.CodigoExterno}?mode=vertical";
                var redeResponse = await client.GetAsync(redeUrl, cancellationToken);

                if (!redeResponse.IsSuccessStatusCode)
                    continue;

                using var sr = await redeResponse.Content.ReadAsStreamAsync(cancellationToken);
                using var redeDoc = await JsonDocument.ParseAsync(sr, cancellationToken: cancellationToken);
                redeMapper.ExtractAndSaveRedes(importacaoId, plano, redeDoc.RootElement);
                await _db.SaveChangesAsync(cancellationToken);
            }
        }

        private static string ExtractOperadoraNome(JsonElement root)
        {
            if (root.TryGetProperty("itens", out var itens) &&
                itens.ValueKind == JsonValueKind.Array &&
                itens.GetArrayLength() > 0)
            {
                return ImportJsonHelper.TryGetString(itens[0], "grupo_nome") ?? "-";
            }

            return "-";
        }

        private static string ExtractCorretor(JsonElement root)
        {
            return root.TryGetProperty("corretor", out var corretorEl) && corretorEl.ValueKind == JsonValueKind.Object
                ? ImportJsonHelper.TryGetString(corretorEl, "nome") ?? "-"
                : "-";
        }
    }
}
