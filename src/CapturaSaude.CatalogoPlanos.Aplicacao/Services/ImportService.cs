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

            if (root.TryGetProperty("itens", out var itensEl) && itensEl.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in itensEl.EnumerateArray())
                {
                    if (!item.TryGetProperty("planos", out var planosEl) || planosEl.ValueKind != JsonValueKind.Array)
                        continue;

                    var planosDoItem = MapPlanosDoItem(operadora.Id, tipoPlano, planosPorIdExterno, planosPorChave, planosEl);
                    MapFaixasDoItem(planosDoItem, item, faixasAdicionadas);
                }
            }

            await _db.SaveChangesAsync(cancellationToken);

            if (simulacaoId.HasValue && planosPorIdExterno.Count > 0)
            {
                var redeUrl = $"https://app.simuladoronline.com/api/pub/simulador/simulacao/view/{token}/rede/{simulacaoId.Value}?mode=vertical";
                var redeResponse = await client.GetAsync(redeUrl, cancellationToken);

                if (redeResponse.IsSuccessStatusCode)
                {
                    using var sr = await redeResponse.Content.ReadAsStreamAsync(cancellationToken);
                    using var redeDoc = await JsonDocument.ParseAsync(sr, cancellationToken: cancellationToken);
                    ExtractAndSaveRedes(planosPorIdExterno, redeDoc.RootElement);
                    await _db.SaveChangesAsync(cancellationToken);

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
                var chavePlano = BuildPlanoKey(planoIdExterno, nomePlano);

                PlanoSaude plano;
                if (planoIdExterno.HasValue && planosPorIdExterno.TryGetValue(planoIdExterno.Value, out var existente))
                {
                    plano = existente;
                }
                else if (planosPorChave.TryGetValue(chavePlano, out existente))
                {
                    plano = existente;

                    if (planoIdExterno.HasValue)
                        planosPorIdExterno[planoIdExterno.Value] = plano;
                }
                else
                {
                    plano = new PlanoSaude
                    {
                        OperadoraId = operadoraId,
                        Nome = nomePlano,
                        Tipo = tipoPlano
                    };

                    _db.Planos.Add(plano);

                    if (planoIdExterno.HasValue)
                        planosPorIdExterno[planoIdExterno.Value] = plano;

                    planosPorChave[chavePlano] = plano;
                }

                planosDoItem.Add(plano);
            }

            return planosDoItem;
        }

        private void MapFaixasDoItem(
            List<PlanoSaude> planosDoItem,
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

                if (!faixaEl.TryGetProperty("planos", out var precosEl) || precosEl.ValueKind != JsonValueKind.Array)
                    continue;

                var precos = precosEl.EnumerateArray().ToList();
                for (var i = 0; i < planosDoItem.Count && i < precos.Count; i++)
                {
                    var preco = TryGetDecimal(precos[i]) ?? 0m;
                    var faixaKey = $"{planosDoItem[i].Id:N}|{NormalizeKey(faixa)}|{preco.ToString(CultureInfo.InvariantCulture)}";

                    if (!faixasAdicionadas.Add(faixaKey))
                        continue;

                    _db.Faixas.Add(new FaixaPrecoPlano
                    {
                        PlanoSaudeId = planosDoItem[i].Id,
                        Faixa = faixa,
                        Preco = preco
                    });
                }
            }
        }

        private void ExtractAndSaveRedes(
            Dictionary<int, PlanoSaude> planosPorIdExterno,
            JsonElement el)
        {
            if (!TryGetObject(el, "redes", out var redesEl))
                return;

            var redesAdicionadas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var redeProp in redesEl.EnumerateObject())
            {
                var redeNode = redeProp.Value;
                var planoIdExterno = TryGetInt(redeNode, "plano_id");

                if (!planoIdExterno.HasValue || !planosPorIdExterno.TryGetValue(planoIdExterno.Value, out var plano))
                    continue;

                if (!TryGetObject(redeNode, "tipos", out var tiposEl))
                    continue;

                ExtractTiposRede(plano, tiposEl, redesAdicionadas);
            }
        }
        private void ExtractTiposRede(PlanoSaude plano, JsonElement tiposEl, HashSet<string> redesAdicionadas)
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

                ExtractCidadesRede(plano, tipoEnum, cidadesEl, redesAdicionadas);
            }
        }

        private void ExtractCidadesRede(
            PlanoSaude plano,
            TipoRede tipoEnum,
            JsonElement cidadesEl,
            HashSet<string> redesAdicionadas)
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

                ExtractCredenciadosRede(plano, tipoEnum, cidade, zona, credenciadosEl, redesAdicionadas);
            }
        }

        private void ExtractCredenciadosRede(
            PlanoSaude plano,
            TipoRede tipoEnum,
            string? cidade,
            string? zona,
            JsonElement credenciadosEl,
            HashSet<string> redesAdicionadas)
        {
            foreach (var cred in credenciadosEl.EnumerateArray())
            {
                if (cred.ValueKind != JsonValueKind.Object)
                    continue;

                var nome = TryGetString(cred, "credenciado_nome")
                    ?? TryGetString(cred, "nome")
                    ?? "-";
                var atendimento = TryGetString(cred, "atends")
                    ?? TryGetString(cred, "atendimento");
                var redeKey = $"{plano.Id:N}|{NormalizeKey(nome)}|{tipoEnum}|{NormalizeKey(cidade)}|{NormalizeKey(zona)}|{NormalizeKey(atendimento)}";

                if (!redesAdicionadas.Add(redeKey))
                    continue;

                _db.Redes.Add(new RedeCredenciada
                {
                    PlanoSaudeId = plano.Id,
                    Nome = nome,
                    Tipo = tipoEnum,
                    Cidade = cidade,
                    Zona = zona,
                    Atendimento = atendimento
                });
            }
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
    }
}
