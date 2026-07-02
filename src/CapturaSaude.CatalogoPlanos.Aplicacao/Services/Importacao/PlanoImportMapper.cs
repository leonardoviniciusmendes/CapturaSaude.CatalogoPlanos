using CapturaSaude.CatalogoPlanos.Dominio;
using CapturaSaude.CatalogoPlanos.Infra.Data;
using System.Globalization;
using System.Text.Json;

namespace CapturaSaude.CatalogoPlanos.Aplicacao.Services.Importacao
{
    internal sealed class PlanoImportMapper
    {
        private readonly AppDbContext _db;

        public PlanoImportMapper(AppDbContext db)
        {
            _db = db;
        }

        public List<PlanoSaude> MapPlanosDoItem(
            Guid operadoraId,
            TipoPlano tipoPlano,
            Dictionary<int, PlanoSaude> planosPorIdExterno,
            Dictionary<string, PlanoSaude> planosPorChave,
            JsonElement planosEl)
        {
            var planosDoItem = new List<PlanoSaude>();

            foreach (var planoEl in planosEl.EnumerateArray())
            {
                var planoIdExterno = ImportJsonHelper.TryGetInt(planoEl, "id");
                var nomePlano = ImportJsonHelper.TryGetString(planoEl, "nome") ?? "Plano";
                var plano = GetOrCreatePlano(operadoraId, tipoPlano, planosPorIdExterno, planosPorChave, planoIdExterno, nomePlano);

                planosDoItem.Add(plano);
            }

            return planosDoItem;
        }

        public List<ColunaPrecoPlano> MapTabelasDoItem(
            Guid operadoraId,
            TipoPlano tipoPlano,
            Dictionary<int, PlanoSaude> planosPorIdExterno,
            Dictionary<string, PlanoSaude> planosPorChave,
            JsonElement item,
            List<PlanoSaude> planosDoItem)
        {
            if (!ImportJsonHelper.TryGetArray(item, "tabelas", out var tabelasEl) || tabelasEl.GetArrayLength() == 0)
                return planosDoItem.Select(plano => new ColunaPrecoPlano(plano, null)).ToList();

            var colunas = new List<ColunaPrecoPlano>();

            foreach (var tabelaEl in tabelasEl.EnumerateArray())
            {
                var planoIdExterno = ImportJsonHelper.TryGetInt(tabelaEl, "plano");
                var nomePlano = ImportJsonHelper.TryGetString(tabelaEl, "plano_desc") ?? "Plano";
                var plano = GetOrCreatePlano(operadoraId, tipoPlano, planosPorIdExterno, planosPorChave, planoIdExterno, nomePlano);

                var tabela = new PlanoTabela
                {
                    PlanoSaudeId = plano.Id,
                    CodigoExterno = ImportJsonHelper.TryGetInt(tabelaEl, "id"),
                    Codigo = ImportJsonHelper.TryGetString(tabelaEl, "codigo"),
                    AcomodacaoNome = ImportJsonHelper.TryGetString(tabelaEl, "acomodacao_nome"),
                    AcomodacaoSigla = ImportJsonHelper.TryGetString(tabelaEl, "acomodacao_sigla"),
                    FaixaSegurados = ImportJsonHelper.TryGetString(tabelaEl, "faixa_segurados"),
                    Descricao = ImportJsonHelper.TryGetString(tabelaEl, "descricao"),
                    DataInicial = ImportJsonHelper.TryGetDateTime(tabelaEl, "data_inicial"),
                    IsAdesao = ImportJsonHelper.TryGetBool(tabelaEl, "is_adesao"),
                    IsPublicada = ImportJsonHelper.TryGetBool(tabelaEl, "is_publicada")
                };

                _db.PlanoTabelas.Add(tabela);
                colunas.Add(new ColunaPrecoPlano(plano, tabela));
            }

            return colunas;
        }

        public void MapFaixasDoItem(
            List<ColunaPrecoPlano> colunasPreco,
            JsonElement item,
            HashSet<string> faixasAdicionadas)
        {
            if (!item.TryGetProperty("valores", out var valoresEl) ||
                valoresEl.ValueKind != JsonValueKind.Object ||
                !valoresEl.TryGetProperty("faixas", out var faixasEl) ||
                faixasEl.ValueKind != JsonValueKind.Array)
            {
                return;
            }

            foreach (var faixaEl in faixasEl.EnumerateArray())
            {
                var faixa = ImportJsonHelper.TryGetString(faixaEl, "label")
                    ?? ImportJsonHelper.TryGetString(faixaEl, "faixa")
                    ?? "-";
                var vidas = ImportJsonHelper.TryGetInt(faixaEl, "vidas");

                if (!faixaEl.TryGetProperty("planos", out var precosEl) || precosEl.ValueKind != JsonValueKind.Array)
                    continue;

                var precos = precosEl.EnumerateArray().ToList();
                for (var i = 0; i < colunasPreco.Count && i < precos.Count; i++)
                {
                    var coluna = colunasPreco[i];
                    var preco = ImportJsonHelper.TryGetDecimal(precos[i]) ?? 0m;
                    var colunaKey = coluna.Tabela?.Id.ToString("N") ?? coluna.Plano.Id.ToString("N");
                    var faixaKey = $"{colunaKey}|{ImportJsonHelper.NormalizeKey(faixa)}|{preco.ToString(CultureInfo.InvariantCulture)}";

                    if (!faixasAdicionadas.Add(faixaKey))
                        continue;

                    _db.Faixas.Add(new FaixaPrecoPlano
                    {
                        PlanoSaudeId = coluna.Plano.Id,
                        PlanoTabelaId = coluna.Tabela?.Id,
                        Faixa = faixa,
                        Vidas = vidas,
                        Preco = preco
                    });
                }
            }
        }

        private PlanoSaude GetOrCreatePlano(
            Guid operadoraId,
            TipoPlano tipoPlano,
            Dictionary<int, PlanoSaude> planosPorIdExterno,
            Dictionary<string, PlanoSaude> planosPorChave,
            int? planoIdExterno,
            string nomePlano)
        {
            var chavePlano = BuildPlanoKey(planoIdExterno, nomePlano);

            if (planoIdExterno.HasValue && planosPorIdExterno.TryGetValue(planoIdExterno.Value, out var existente))
                return existente;

            if (planosPorChave.TryGetValue(chavePlano, out existente))
            {
                if (planoIdExterno.HasValue)
                    planosPorIdExterno[planoIdExterno.Value] = existente;

                return existente;
            }

            var plano = new PlanoSaude
            {
                OperadoraId = operadoraId,
                CodigoExterno = planoIdExterno,
                Nome = nomePlano,
                Tipo = tipoPlano
            };

            _db.Planos.Add(plano);

            if (planoIdExterno.HasValue)
                planosPorIdExterno[planoIdExterno.Value] = plano;

            planosPorChave[chavePlano] = plano;

            return plano;
        }

        private static string BuildPlanoKey(int? planoIdExterno, string nomePlano)
        {
            return planoIdExterno.HasValue
                ? $"id:{planoIdExterno.Value}"
                : $"nome:{ImportJsonHelper.NormalizeKey(nomePlano)}";
        }
    }

    internal sealed record ColunaPrecoPlano(PlanoSaude Plano, PlanoTabela? Tabela);
}
