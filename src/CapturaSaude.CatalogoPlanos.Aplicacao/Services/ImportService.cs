using CapturaSaude.CatalogoPlanos.Dominio;
using CapturaSaude.CatalogoPlanos.Infra.Data;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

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
            var token = ExtractToken(url);
            var importacao = new ImportacaoSimulacao { Url = url, Token = token };
            _db.Importacoes.Add(importacao);
            await _db.SaveChangesAsync();
            return importacao;
        }

        public async Task ProcessPendingAsync(CancellationToken cancellationToken = default)
        {
            var pendentes = await _db.Importacoes.Where(i => i.Status == StatusImportacao.Pendente).ToListAsync(cancellationToken);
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

            var simulacaoId = TryGetInt(root, "id");
            var modalidade = TryGetString(root, "modalidade_nome") ?? TryGetString(root, "modalidadeDescricao");
            var tipoPlano = MapTipoPlano(modalidade, TryGetBool(root, "adesao"));
            var operadoraNome = "-";
            var corretor = "-";


            if (root.TryGetProperty("itens", out var itens) &&
                itens.ValueKind == JsonValueKind.Array &&
                itens.GetArrayLength() > 0)
            {
                var primeiroItem = itens[0];

                operadoraNome = TryGetString(primeiroItem, "grupo_nome") ?? operadoraNome;
            }
            if (root.TryGetProperty("corretor", out var corretorEl) && corretorEl.ValueKind == JsonValueKind.Object)
                corretor = TryGetString(corretorEl, "nome") ?? corretor;

            var operadora = new Operadora
            {
                ImportacaoSimulacaoId = imp.Id,
                Nome = operadoraNome,
                Modalidade = modalidade,
                Corretor = corretor
            };

            _db.Operadoras.Add(operadora);
            await _db.SaveChangesAsync(cancellationToken);

            var planosPorIdExterno = new Dictionary<int, PlanoSaude>();
            var planosPorChave = new Dictionary<string, PlanoSaude>(StringComparer.OrdinalIgnoreCase);
            var faixasAdicionadas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var informacoesAdicionadas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (root.TryGetProperty("itens", out var itensEl) && itensEl.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in itensEl.EnumerateArray())
                {
                    if (!item.TryGetProperty("planos", out var planosEl) || planosEl.ValueKind != JsonValueKind.Array)
                        continue;

                    var planosDoItem = MapPlanosDoItem(operadora.Id, tipoPlano, planosPorIdExterno, planosPorChave, planosEl);
                    var colunasPreco = MapTabelasDoItem(operadora.Id, tipoPlano, planosPorIdExterno,  item, planosDoItem);
                    MapFaixasDoItem(colunasPreco, item, faixasAdicionadas);
                    MapInformacoesDoItem(planosDoItem.Distinct().ToList(), item, informacoesAdicionadas);
                }
            }

            await _db.SaveChangesAsync(cancellationToken);
            
            if (simulacaoId.HasValue && planosPorIdExterno.Count > 0)
            {
                foreach (var plano in planosPorIdExterno.Values)
                {
                    var redeUrl = $"https://app.simuladoronline.com/api/pub/simulador/simulacao/view/{token}/rede/{plano.CodigoExterno}?mode=vertical";
                    var redeResponse = await client.GetAsync(redeUrl, cancellationToken);

                    if (redeResponse.IsSuccessStatusCode)
                    {
                        using var sr = await redeResponse.Content.ReadAsStreamAsync(cancellationToken);
                        using var redeDoc = await JsonDocument.ParseAsync(sr, cancellationToken: cancellationToken);
                        ExtractAndSaveRedes(
                            plano,
                            redeDoc.RootElement);
                        await _db.SaveChangesAsync(cancellationToken);

                    }

                }
            }
        }

        private List<PlanoSaude> MapPlanosDoItem(
            Guid operadoraId,
            TipoPlano tipoPlano,
            Dictionary<int, PlanoSaude> planosPorIdExterno,
            Dictionary<string, PlanoSaude> planosPorChave,
            JsonElement planosEl)
        {
            var planosDoItem = new List<PlanoSaude>();

            foreach (var planoEl in planosEl.EnumerateArray())
            {
                var planoIdExterno = TryGetInt(planoEl, "id");
                var nomePlano = TryGetString(planoEl, "nome") ?? "Plano";
                var plano = GetOrCreatePlano(operadoraId, tipoPlano, planosPorIdExterno,  planoIdExterno, nomePlano);

                planosDoItem.Add(plano);
            }

            return planosDoItem;
        }

        private PlanoSaude GetOrCreatePlano(
            Guid operadoraId,
            TipoPlano tipoPlano,
            Dictionary<int, PlanoSaude> planosPorIdExterno,
            int? planoIdExterno,
            string nomePlano)
        {
            var chavePlano = BuildPlanoKey(planoIdExterno, nomePlano);

            if (planoIdExterno.HasValue && planosPorIdExterno.TryGetValue(planoIdExterno.Value, out var existente))
                return existente;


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


            return plano;
        }

        private void MapFaixasDoItem(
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
                var faixa = TryGetString(faixaEl, "label") ?? TryGetString(faixaEl, "faixa") ?? "-";
                var vidas = TryGetInt(faixaEl, "vidas");

                if (!faixaEl.TryGetProperty("planos", out var precosEl) || precosEl.ValueKind != JsonValueKind.Array)
                    continue;

                var precos = precosEl.EnumerateArray().ToList();
                for (var i = 0; i < colunasPreco.Count && i < precos.Count; i++)
                {
                    var coluna = colunasPreco[i];
                    var preco = TryGetDecimal(precos[i]) ?? 0m;
                    var colunaKey = coluna.Tabela?.Id.ToString("N") ?? coluna.Plano.Id.ToString("N");
                    var faixaKey = $"{colunaKey}|{NormalizeKey(faixa)}|{preco.ToString(CultureInfo.InvariantCulture)}";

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

        private List<ColunaPrecoPlano> MapTabelasDoItem(
            Guid operadoraId,
            TipoPlano tipoPlano,
            Dictionary<int, PlanoSaude> planosPorIdExterno,
            JsonElement item,
            List<PlanoSaude> planosDoItem)
        {
            if (!TryGetArray(item, "tabelas", out var tabelasEl) || tabelasEl.GetArrayLength() == 0)
                return planosDoItem.Select(plano => new ColunaPrecoPlano(plano, null)).ToList();

            var colunas = new List<ColunaPrecoPlano>();

            foreach (var tabelaEl in tabelasEl.EnumerateArray())
            {
                var planoIdExterno = TryGetInt(tabelaEl, "plano");
                var nomePlano = TryGetString(tabelaEl, "plano_desc") ?? "Plano";
                var plano = GetOrCreatePlano(operadoraId, tipoPlano, planosPorIdExterno,  planoIdExterno, nomePlano);

                var tabela = new PlanoTabela
                {
                    PlanoSaudeId = plano.Id,
                    CodigoExterno = TryGetInt(tabelaEl, "id"),
                    Codigo = TryGetString(tabelaEl, "codigo"),
                    AcomodacaoNome = TryGetString(tabelaEl, "acomodacao_nome"),
                    AcomodacaoSigla = TryGetString(tabelaEl, "acomodacao_sigla"),
                    FaixaSegurados = TryGetString(tabelaEl, "faixa_segurados"),
                    Descricao = TryGetString(tabelaEl, "descricao"),
                    DataInicial = TryGetDateTime(tabelaEl, "data_inicial"),
                    IsAdesao = TryGetBool(tabelaEl, "is_adesao"),
                    IsPublicada = TryGetBool(tabelaEl, "is_publicada")
                };

                _db.PlanoTabelas.Add(tabela);
                colunas.Add(new ColunaPrecoPlano(plano, tabela));
            }

            return colunas;
        }

        private void MapInformacoesDoItem(
            List<PlanoSaude> planosDoItem,
            JsonElement item,
            HashSet<string> informacoesAdicionadas)
        {
            if (!TryGetObject(item, "info", out var infoEl))
                return;

            var ordem = 0;

            foreach (var infoProp in infoEl.EnumerateObject())
            {
                if (string.Equals(infoProp.Name, "infos_gerais", StringComparison.OrdinalIgnoreCase))
                {
                    MapInfosGerais(planosDoItem, infoProp.Value, informacoesAdicionadas, ref ordem);
                    continue;
                }

                MapInfoCategoria(planosDoItem, NormalizeCategoria(infoProp.Name), infoProp.Value, informacoesAdicionadas, ref ordem);
            }
        }

        private void MapInfosGerais(
            List<PlanoSaude> planosDoItem,
            JsonElement infosGeraisEl,
            HashSet<string> informacoesAdicionadas,
            ref int ordem)
        {
            if (infosGeraisEl.ValueKind != JsonValueKind.Array)
                return;

            foreach (var info in infosGeraisEl.EnumerateArray())
            {
                if (info.ValueKind != JsonValueKind.Object)
                    continue;

                var categoria = NormalizeCategoria(TryGetString(info, "tipo") ?? "Informacoes Gerais");
                var conteudo = TryGetString(info, "conteudo");
                AddInformacaoPlanos(planosDoItem, categoria, conteudo, informacoesAdicionadas, ref ordem);
            }
        }

        private void MapInfoCategoria(
            List<PlanoSaude> planosDoItem,
            string categoria,
            JsonElement value,
            HashSet<string> informacoesAdicionadas,
            ref int ordem)
        {
            if (value.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in value.EnumerateArray())
                {
                    var conteudo = ExtractConteudoInformacao(item);
                    AddInformacaoPlanos(planosDoItem, categoria, conteudo, informacoesAdicionadas, ref ordem);
                }

                return;
            }

            AddInformacaoPlanos(planosDoItem, categoria, ExtractConteudoInformacao(value), informacoesAdicionadas, ref ordem);
        }

        private void AddInformacaoPlanos(
            List<PlanoSaude> planosDoItem,
            string categoria,
            string? conteudo,
            HashSet<string> informacoesAdicionadas,
            ref int ordem)
        {
            if (string.IsNullOrWhiteSpace(conteudo))
                return;

            foreach (var plano in planosDoItem)
            {
                var key = $"{plano.Id:N}|{NormalizeKey(categoria)}|{NormalizeKey(conteudo)}";
                if (!informacoesAdicionadas.Add(key))
                    continue;

                _db.PlanoInformacoes.Add(new PlanoInformacao
                {
                    PlanoSaudeId = plano.Id,
                    Categoria = categoria,
                    Conteudo = conteudo.Trim(),
                    Ordem = ordem++
                });
            }
        }

        private void ExtractAndSaveRedes(
            PlanoSaude planoaprocessar,
            JsonElement el)
        {
            if (!TryGetObject(el, "redes", out var redesEl))
                return;

            var redesAdicionadas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var stats = new RedesImportStats();

            foreach (var redeProp in redesEl.EnumerateObject())
            {
                var redeNode = redeProp.Value;

                if (redeNode.ValueKind != JsonValueKind.Object)
                    continue;

                var planoIdExterno = TryGetInt(redeNode, "plano_id");
                var nomePlano = TryGetString(redeNode, "plano") ?? "Plano";

                if (!planoIdExterno.HasValue)
                {
                    stats.IgnoradasPlanoNaoEncontrado += CountCredenciadosRede(redeNode);
                    continue;
                }

                if (!TryGetObject(redeNode, "tipos", out var tiposEl))
                    continue;


                    var listaPlano = new Dictionary<int, PlanoSaude> { { planoaprocessar.CodigoExterno.Value, planoaprocessar } };

                var plano = GetOrCreatePlano(
                    planoaprocessar.Operadora.Id,

                    planoaprocessar.Tipo,
                    listaPlano,
                    planoIdExterno,
                    nomePlano);

                ExtractTiposRede(plano, tiposEl, redesAdicionadas, stats);
            }

            _db.Logs.Add(new LogImportacao
            {
                ImportacaoSimulacaoId = planoaprocessar.Operadora.ImportacaoSimulacaoId,
                Mensagem = $"Redes credenciadas: encontradas={stats.Encontradas}; importadas={stats.Importadas}; ignoradasDuplicidade={stats.IgnoradasDuplicidade}; ignoradasPlanoNaoEncontrado={stats.IgnoradasPlanoNaoEncontrado}"
            });
        }

        private void ExtractTiposRede(
            PlanoSaude plano,
            JsonElement tiposEl,
            HashSet<string> redesAdicionadas,
            RedesImportStats stats)
        {
            foreach (var tipoProp in tiposEl.EnumerateObject())
            {
                var tipoObj = tipoProp.Value;

                if (tipoObj.ValueKind != JsonValueKind.Object)
                    continue;

                var tipoNome = TryGetString(tipoObj, "tipo") ?? tipoProp.Name;
                var tipoEnum = MapTipoRede(tipoNome);

                if (!TryGetObject(tipoObj, "cidades", out var cidadesEl))
                    continue;

                ExtractCidadesRede(plano, tipoEnum, cidadesEl, redesAdicionadas, stats);
            }
        }

        private void ExtractCidadesRede(
            PlanoSaude plano,
            TipoRede tipoEnum,
            JsonElement cidadesEl,
            HashSet<string> redesAdicionadas,
            RedesImportStats stats)
        {
            foreach (var cityProp in cidadesEl.EnumerateObject())
            {
                var cityObj = cityProp.Value;

                if (cityObj.ValueKind != JsonValueKind.Object)
                    continue;

                var cidade = TryGetString(cityObj, "cidade")
                    ?? TryGetString(cityObj, "titulo");

                var zona = TryGetString(cityObj, "zona");

                if (!TryGetArray(cityObj, "credenciados", out var credenciadosEl))
                    continue;

                ExtractCredenciadosRede(plano, tipoEnum, cidade, zona, credenciadosEl, redesAdicionadas, stats);
            }
        }

        private void ExtractCredenciadosRede(
            PlanoSaude plano,
            TipoRede tipoEnum,
            string? cidade,
            string? zona,
            JsonElement credenciadosEl,
            HashSet<string> redesAdicionadas,
            RedesImportStats stats)
        {
            foreach (var cred in credenciadosEl.EnumerateArray())
            {
                if (cred.ValueKind != JsonValueKind.Object)
                    continue;

                stats.Encontradas++;

                var nome = TryGetString(cred, "credenciado_nome")
                    ?? TryGetString(cred, "nome")
                    ?? "-";
                var atendimento = TryGetString(cred, "atends")
                    ?? TryGetString(cred, "atendimento");
                var codigoExterno = TryGetInt(cred, "id");
                var redeKey = BuildRedeCredenciadaKey(plano.Id, tipoEnum, cidade, zona, codigoExterno, nome);

                if (!redesAdicionadas.Add(redeKey))
                {
                    stats.IgnoradasDuplicidade++;
                    continue;
                }

                _db.Redes.Add(new RedeCredenciada
                {
                    PlanoSaudeId = plano.Id,
                    CodigoExterno = codigoExterno,
                    Nome = nome,
                    Tipo = tipoEnum,
                    Cidade = cidade,
                    Zona = zona,
                    Atendimento = atendimento
                });

                stats.Importadas++;
            }
        }

        private static string BuildRedeCredenciadaKey(
            Guid planoSaudeId,
            TipoRede tipoRede,
            string? cidade,
            string? zona,
            int? credenciadoId,
            string nomeCredenciado)
        {
            var credenciadoKey = credenciadoId.HasValue
                ? credenciadoId.Value.ToString(CultureInfo.InvariantCulture)
                : string.Empty;

            return $"{planoSaudeId:N}|{tipoRede}|{NormalizeKey(cidade)}|{NormalizeKey(zona)}|{credenciadoKey}|{NormalizeKey(nomeCredenciado)}";
        }

        private static int CountCredenciadosRede(JsonElement redeNode)
        {
            if (!TryGetObject(redeNode, "tipos", out var tiposEl))
                return 0;

            var count = 0;

            foreach (var tipoProp in tiposEl.EnumerateObject())
            {
                var tipoObj = tipoProp.Value;

                if (!TryGetObject(tipoObj, "cidades", out var cidadesEl))
                    continue;

                foreach (var cityProp in cidadesEl.EnumerateObject())
                {
                    if (TryGetArray(cityProp.Value, "credenciados", out var credenciadosEl))
                        count += credenciadosEl.GetArrayLength();
                }
            }

            return count;
        }

        private static bool TryGetObject(
            JsonElement el,
            string propertyName,
            out JsonElement value)
        {
            value = default;

            return el.ValueKind == JsonValueKind.Object &&
                   el.TryGetProperty(propertyName, out value) &&
                   value.ValueKind == JsonValueKind.Object;
        }

        private static bool TryGetArray(
            JsonElement el,
            string propertyName,
            out JsonElement value)
        {
            value = default;

            return el.ValueKind == JsonValueKind.Object &&
                   el.TryGetProperty(propertyName, out value) &&
                   value.ValueKind == JsonValueKind.Array;
        }

        private static string BuildPlanoKey(int? planoIdExterno, string nomePlano)
        {
            return planoIdExterno.HasValue
                ? $"id:{planoIdExterno.Value}"
                : $"nome:{NormalizeKey(nomePlano)}";
        }

        private static string NormalizeKey(string? value)
        {
            return string.IsNullOrWhiteSpace(value)
                ? string.Empty
                : value.Trim().ToLowerInvariant();
        }

        private static string NormalizeCategoria(string categoria)
        {
            var value = categoria.Replace("_", " ").Trim();

            return value.ToLowerInvariant() switch
            {
                "carencia" => "Carencia",
                "reembolso" => "Reembolso",
                "elegibilidade" => "Elegibilidade",
                "vencimentos" => "Vencimentos",
                "opcionais" => "Opcionais",
                "area de abrangencia" => "Area de Abrangencia",
                "area de comercializacao" => "Area de Comercializacao",
                _ => CultureInfo.InvariantCulture.TextInfo.ToTitleCase(value.ToLowerInvariant())
            };
        }

        private static string? ExtractConteudoInformacao(JsonElement value)
        {
            return value.ValueKind switch
            {
                JsonValueKind.String => value.GetString(),
                JsonValueKind.Number or JsonValueKind.True or JsonValueKind.False => value.ToString(),
                JsonValueKind.Object => TryGetString(value, "conteudo") ??
                                        TryGetString(value, "descricao") ??
                                        TryGetString(value, "texto") ??
                                        value.GetRawText(),
                _ => value.GetRawText()
            };
        }

        private static string? TryGetString(JsonElement el, string name)
        {
            if (el.ValueKind != JsonValueKind.Object) return null;
            if (!el.TryGetProperty(name, out var v)) return null;

            if (v.ValueKind == JsonValueKind.String) return v.GetString();
            if (v.ValueKind == JsonValueKind.Number || v.ValueKind == JsonValueKind.True || v.ValueKind == JsonValueKind.False) return v.ToString();

            return null;
        }

        private static int? TryGetInt(JsonElement el, string name)
        {
            if (el.ValueKind != JsonValueKind.Object) return null;
            if (!el.TryGetProperty(name, out var v)) return null;

            if (v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var number)) return number;
            if (v.ValueKind == JsonValueKind.String && int.TryParse(v.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var textNumber)) return textNumber;

            return null;
        }

        private static bool? TryGetBool(JsonElement el, string name)
        {
            if (el.ValueKind != JsonValueKind.Object) return null;
            if (!el.TryGetProperty(name, out var v)) return null;

            if (v.ValueKind == JsonValueKind.True) return true;
            if (v.ValueKind == JsonValueKind.False) return false;
            if (v.ValueKind == JsonValueKind.String && bool.TryParse(v.GetString(), out var parsed)) return parsed;

            return null;
        }

        private static DateTime? TryGetDateTime(JsonElement el, string name)
        {
            if (el.ValueKind != JsonValueKind.Object) return null;
            if (!el.TryGetProperty(name, out var v) || v.ValueKind != JsonValueKind.String) return null;

            return DateTime.TryParse(v.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var date)
                ? date
                : null;
        }

        private static decimal? TryGetDecimal(JsonElement el)
        {
            if (el.ValueKind == JsonValueKind.Number && el.TryGetDecimal(out var number)) return number;

            if (el.ValueKind == JsonValueKind.String)
            {
                var value = el.GetString();
                if (decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var invariant)) return invariant;
                if (decimal.TryParse(value, NumberStyles.Number, new CultureInfo("pt-BR"), out var ptBr)) return ptBr;
            }

            return null;
        }

        private static TipoRede MapTipoRede(string tipo)
        {
            var ts = (tipo ?? string.Empty).ToLowerInvariant();
            if (ts.Contains("hospit")) return TipoRede.Hospital;
            if (ts.Contains("clin")) return TipoRede.Clinica;
            if (ts.Contains("lab")) return TipoRede.Laboratorio;
            return TipoRede.Outros;
        }

        private static TipoPlano MapTipoPlano(string? modalidade, bool? adesao)
        {
            if (adesao == true) return TipoPlano.Adesao;

            var value = (modalidade ?? string.Empty).ToLowerInvariant();
            if (value.Contains("individual")) return TipoPlano.Individual;
            if (value.Contains("familiar")) return TipoPlano.Familiar;
            if (value.Contains("empresa") || value.Contains("pj")) return TipoPlano.Empresarial;
            if (value.Contains("ades")) return TipoPlano.Adesao;
            if (value.Contains("pne")) return TipoPlano.Pne;

            return TipoPlano.NaoIdentificado;
        }

        private static string ExtractToken(string url)
        {
            try
            {
                var u = new Uri(url);
                var parts = u.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
                var viewIndex = Array.FindIndex(parts, p => string.Equals(p, "view", StringComparison.OrdinalIgnoreCase));

                if (viewIndex >= 0 && viewIndex + 1 < parts.Length)
                    return parts[viewIndex + 1];

                return parts.LastOrDefault() ?? string.Empty;
            }
            catch
            {
                return string.Empty;
            }
        }

        private sealed record ColunaPrecoPlano(PlanoSaude Plano, PlanoTabela? Tabela);

        private sealed class RedesImportStats
        {
            public int Encontradas { get; set; }
            public int Importadas { get; set; }
            public int IgnoradasDuplicidade { get; set; }
            public int IgnoradasPlanoNaoEncontrado { get; set; }
        }
    }
}
