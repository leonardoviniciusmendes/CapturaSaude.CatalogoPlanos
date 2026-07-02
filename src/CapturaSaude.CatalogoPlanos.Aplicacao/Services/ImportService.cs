using CapturaSaude.CatalogoPlanos.Dominio;
using CapturaSaude.CatalogoPlanos.Infra.Data;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using System.Linq;
using System;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;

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

            // Extract basic fields
            var root = doc.RootElement;
            var operadoraNome = TryGetString(root, "operadora") ?? TryGetString(root, "operadoraNome") ?? TryGetString(root, "operator") ?? "-";
            var modalidade = TryGetString(root, "modalidade") ?? TryGetString(root, "modalidadeDescricao");
            var corretor = TryGetString(root, "corretor") ?? TryGetString(root, "broker");

            var operadora = new Operadora { ImportacaoSimulacaoId = imp.Id, Nome = operadoraNome, Modalidade = modalidade, Corretor = corretor };
            _db.Operadoras.Add(operadora);
            await _db.SaveChangesAsync(cancellationToken);

            // Extract planos array
            if (root.TryGetProperty("planos", out var planosEl) && planosEl.ValueKind == JsonValueKind.Array)
            {
                foreach (var p in planosEl.EnumerateArray())
                {
                    var plano = new PlanoSaude { OperadoraId = operadora.Id, Nome = TryGetString(p, "nome") ?? TryGetString(p, "name") ?? "Plano" };
                    _db.Planos.Add(plano);
                    await _db.SaveChangesAsync(cancellationToken);

                    // faixas
                    if (p.TryGetProperty("tabelaValores", out var tabelas) && tabelas.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var t in tabelas.EnumerateArray())
                        {
                            var faixa = TryGetString(t, "faixa") ?? TryGetString(t, "idade") ?? "-";
                            var preco = TryGetDecimal(t, "preco") ?? TryGetDecimal(t, "valor") ?? 0m;
                            _db.Faixas.Add(new FaixaPrecoPlano { PlanoSaudeId = plano.Id, Faixa = faixa, Preco = preco });
                        }
                    }

                    // redes: try to find redeIds
                    var redeIds = new List<string>();
                    CollectRedeIds(root, redeIds);
                    foreach (var rid in redeIds.Distinct())
                    {
                        var redeUrl = $"https://app.simuladoronline.com/api/pub/simulador/simulacao/view/{token}/rede/{rid}?mode=vertical";
                        var rres = await client.GetAsync(redeUrl, cancellationToken);
                        if (!rres.IsSuccessStatusCode) continue;
                        using var sr = await rres.Content.ReadAsStreamAsync(cancellationToken);
                        using var rdoc = await JsonDocument.ParseAsync(sr, cancellationToken: cancellationToken);
                        ExtractAndSaveRedes(plano, rdoc.RootElement);
                    }
                }
            }

            await _db.SaveChangesAsync(cancellationToken);
        }

        private static string? TryGetString(JsonElement el, string name)
        {
            if (el.ValueKind != JsonValueKind.Object) return null;
            if (el.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String) return v.GetString();
            return null;
        }

        private static decimal? TryGetDecimal(JsonElement el, string name)
        {
            if (el.ValueKind != JsonValueKind.Object) return null;
            if (el.TryGetProperty(name, out var v) && (v.ValueKind == JsonValueKind.Number || v.ValueKind == JsonValueKind.String))
            {
                if (v.ValueKind == JsonValueKind.Number && v.TryGetDecimal(out var d)) return d;
                if (v.ValueKind == JsonValueKind.String && Decimal.TryParse(v.GetString(), out var d2)) return d2;
            }
            return null;
        }

        private static void CollectRedeIds(JsonElement el, List<string> outList)
        {
            if (el.ValueKind == JsonValueKind.Object)
            {
                foreach (var p in el.EnumerateObject())
                {
                    if (p.Name.ToLower().Contains("rede") && (p.Value.ValueKind == JsonValueKind.String || p.Value.ValueKind == JsonValueKind.Number))
                    {
                        outList.Add(p.Value.ToString());
                    }
                    else
                    {
                        CollectRedeIds(p.Value, outList);
                    }
                }
            }
            else if (el.ValueKind == JsonValueKind.Array)
            {
                foreach (var a in el.EnumerateArray()) CollectRedeIds(a, outList);
            }
        }

        private void ExtractAndSaveRedes(PlanoSaude plano, JsonElement el)
        {
            // Handle structured responses like the one returned by /rede/{id}
            // Expected shape: { redes: { <id>: { tipos: { <t>: { cidades: { <c>: { credenciados: [...] } } } } } } }
            if (el.ValueKind == JsonValueKind.Object && el.TryGetProperty("redes", out var redesEl) && redesEl.ValueKind == JsonValueKind.Object)
            {
                foreach (var redeProp in redesEl.EnumerateObject())
                {
                    var redeNode = redeProp.Value;
                    if (redeNode.ValueKind != JsonValueKind.Object) continue;

                    if (redeNode.TryGetProperty("tipos", out var tiposEl) && tiposEl.ValueKind == JsonValueKind.Object)
                    {
                        foreach (var tipoProp in tiposEl.EnumerateObject())
                        {
                            var tipoObj = tipoProp.Value;
                            var tipoNome = TryGetString(tipoObj, "tipo") ?? tipoProp.Name;
                            var tipoEnum = MapTipoRede(tipoNome);

                            if (tipoObj.TryGetProperty("cidades", out var cidadesEl) && cidadesEl.ValueKind == JsonValueKind.Object)
                            {
                                foreach (var cityProp in cidadesEl.EnumerateObject())
                                {
                                    var cityObj = cityProp.Value;
                                    var cidade = TryGetString(cityObj, "cidade") ?? TryGetString(cityObj, "titulo");
                                    var zona = TryGetString(cityObj, "zona") ?? TryGetString(cityObj, "titulo");

                                    if (cityObj.TryGetProperty("credenciados", out var credArr) && credArr.ValueKind == JsonValueKind.Array)
                                    {
                                        foreach (var cred in credArr.EnumerateArray())
                                        {
                                            var nome = TryGetString(cred, "credenciado_nome") ?? TryGetString(cred, "nome") ?? "-";
                                            var atendimento = TryGetString(cred, "atends") ?? TryGetString(cred, "atendimento");

                                            var rede = new RedeCredenciada
                                            {
                                                PlanoSaudeId = plano.Id,
                                                Nome = nome,
                                                Tipo = tipoEnum,
                                                Cidade = cidade,
                                                Zona = zona,
                                                Atendimento = atendimento
                                            };
                                            _db.Redes.Add(rede);
                                        }
                                    }
                                }
                            }
                        }
                    }
                    else
                    {
                        // Fallback: recursively search for arrays named 'credenciados' or similar
                        CollectAndSaveCredenciados(plano, redeNode);
                    }
                }
                return;
            }

            // Generic fallback: scan arrays for provider-like items
            var lists = new List<JsonElement>();
            if (el.ValueKind == JsonValueKind.Object)
            {
                foreach (var p in el.EnumerateObject())
                {
                    if (p.Name.ToLower().Contains("credenc") || p.Name.ToLower().Contains("providers") || p.Name.ToLower().Contains("items"))
                    {
                        if (p.Value.ValueKind == JsonValueKind.Array) lists.Add(p.Value);
                    }
                    else
                    {
                        if (p.Value.ValueKind == JsonValueKind.Array) lists.Add(p.Value);
                    }
                }
            }

            foreach (var list in lists)
            {
                foreach (var item in list.EnumerateArray())
                {
                    var nome = TryGetString(item, "nome") ?? TryGetString(item, "name") ?? TryGetString(item, "credenciado_nome") ?? "-";
                    var tipoStr = TryGetString(item, "tipo") ?? TryGetString(item, "categoria") ?? string.Empty;
                    var tipo = MapTipoRede(tipoStr);

                    var estado = TryGetString(item, "estado") ?? TryGetString(item, "state");
                    var cidade = TryGetString(item, "cidade") ?? TryGetString(item, "city");
                    var bairro = TryGetString(item, "bairro") ?? TryGetString(item, "district");
                    var cep = TryGetString(item, "cep") ?? TryGetString(item, "zip");
                    var zona = TryGetString(item, "zona") ?? TryGetString(item, "zone");
                    var atendimento = TryGetString(item, "atendimento") ?? TryGetString(item, "service") ?? TryGetString(item, "atends");
                    var score = TryGetDecimal(item, "score") ?? TryGetDecimal(item, "nota");

                    var rede = new RedeCredenciada
                    {
                        PlanoSaudeId = plano.Id,
                        Nome = nome,
                        Tipo = tipo,
                        Estado = estado,
                        Cidade = cidade,
                        Bairro = bairro,
                        Cep = cep,
                        Zona = zona,
                        Atendimento = atendimento,
                        Score = score
                    };
                    _db.Redes.Add(rede);
                }
            }
        }

        private static TipoRede MapTipoRede(string tipo)
        {
            var ts = (tipo ?? string.Empty).ToLower();
            if (ts.Contains("hospit") || ts.Contains("hospital")) return TipoRede.Hospital;
            if (ts.Contains("clin")) return TipoRede.Clinica;
            if (ts.Contains("lab")) return TipoRede.Laboratorio;
            return TipoRede.Outros;
        }

        private void CollectAndSaveCredenciados(PlanoSaude plano, JsonElement el)
        {
            if (el.ValueKind == JsonValueKind.Object)
            {
                foreach (var p in el.EnumerateObject())
                {
                    if (p.Name.ToLower().Contains("credenc") && p.Value.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var item in p.Value.EnumerateArray())
                        {
                            var nome = TryGetString(item, "credenciado_nome") ?? TryGetString(item, "nome") ?? "-";
                            var atendimento = TryGetString(item, "atends") ?? TryGetString(item, "atendimento");
                            var cidade = TryGetString(item, "cidade");
                            var zona = TryGetString(item, "zona");
                            var tipo = MapTipoRede(TryGetString(item, "tipo") ?? TryGetString(item, "categoria") ?? string.Empty);

                            _db.Redes.Add(new RedeCredenciada
                            {
                                PlanoSaudeId = plano.Id,
                                Nome = nome,
                                Tipo = tipo,
                                Cidade = cidade,
                                Zona = zona,
                                Atendimento = atendimento
                            });
                        }
                    }
                    else
                    {
                        CollectAndSaveCredenciados(plano, p.Value);
                    }
                }
            }
            else if (el.ValueKind == JsonValueKind.Array)
            {
                foreach (var a in el.EnumerateArray()) CollectAndSaveCredenciados(plano, a);
            }
        }

        private static string ExtractToken(string url)
        {
            try
            {
                var u = new Uri(url);
                var parts = u.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
                return parts.Last();
            }
            catch { return string.Empty; }
        }
    }
}
