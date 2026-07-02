using CapturaSaude.CatalogoPlanos.Dominio;
using CapturaSaude.CatalogoPlanos.Infra.Data;
using System.Globalization;
using System.Text.Json;

namespace CapturaSaude.CatalogoPlanos.Aplicacao.Services.Importacao
{
    internal sealed class RedeCredenciadaImportMapper
    {
        private readonly AppDbContext _db;

        public RedeCredenciadaImportMapper(AppDbContext db)
        {
            _db = db;
        }

        public void ExtractAndSaveRedes(
            Guid importacaoId,
            PlanoSaude planoaprocessar,
            JsonElement el)
        {
            if (!ImportJsonHelper.TryGetObject(el, "redes", out var redesEl))
                return;

            var redesAdicionadas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var stats = new RedesImportStats();

            foreach (var redeProp in redesEl.EnumerateObject())
            {
                var redeNode = redeProp.Value;

                if (redeNode.ValueKind != JsonValueKind.Object)
                    continue;

                var planoIdExterno = ImportJsonHelper.TryGetInt(redeNode, "plano_id");

                if (!planoIdExterno.HasValue)
                {
                    stats.IgnoradasPlanoNaoEncontrado += CountCredenciadosRede(redeNode);
                    continue;
                }

                if (!ImportJsonHelper.TryGetObject(redeNode, "tipos", out var tiposEl))
                    continue;

                //if (planoaprocessar.CodigoExterno.HasValue &&
                //    planoIdExterno.Value != planoaprocessar.CodigoExterno.Value)
                //{
                //    stats.IgnoradasPlanoNaoEncontrado += CountCredenciadosRede(redeNode);
                //    continue;
                //}

                ExtractTiposRede(planoaprocessar, tiposEl, redesAdicionadas, stats);
            }

            _db.Logs.Add(new LogImportacao
            {
                ImportacaoSimulacaoId = importacaoId,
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

                var tipoNome = ImportJsonHelper.TryGetString(tipoObj, "tipo") ?? tipoProp.Name;
                var tipoEnum = ImportJsonHelper.MapTipoRede(tipoNome);

                if (!ImportJsonHelper.TryGetObject(tipoObj, "cidades", out var cidadesEl))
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

                var cidade = ImportJsonHelper.TryGetString(cityObj, "cidade")
                    ?? ImportJsonHelper.TryGetString(cityObj, "titulo");
                var zona = ImportJsonHelper.TryGetString(cityObj, "zona");

                if (!ImportJsonHelper.TryGetArray(cityObj, "credenciados", out var credenciadosEl))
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

                var nome = ImportJsonHelper.TryGetString(cred, "credenciado_nome")
                    ?? ImportJsonHelper.TryGetString(cred, "nome")
                    ?? "-";
                var atendimento = ImportJsonHelper.TryGetString(cred, "atends")
                    ?? ImportJsonHelper.TryGetString(cred, "atendimento");
                var codigoExterno = ImportJsonHelper.TryGetInt(cred, "id");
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

            return $"{planoSaudeId:N}|{tipoRede}|{ImportJsonHelper.NormalizeKey(cidade)}|{ImportJsonHelper.NormalizeKey(zona)}|{credenciadoKey}|{ImportJsonHelper.NormalizeKey(nomeCredenciado)}";
        }

        private static int CountCredenciadosRede(JsonElement redeNode)
        {
            if (!ImportJsonHelper.TryGetObject(redeNode, "tipos", out var tiposEl))
                return 0;

            var count = 0;

            foreach (var tipoProp in tiposEl.EnumerateObject())
            {
                var tipoObj = tipoProp.Value;

                if (!ImportJsonHelper.TryGetObject(tipoObj, "cidades", out var cidadesEl))
                    continue;

                foreach (var cityProp in cidadesEl.EnumerateObject())
                {
                    if (ImportJsonHelper.TryGetArray(cityProp.Value, "credenciados", out var credenciadosEl))
                        count += credenciadosEl.GetArrayLength();
                }
            }

            return count;
        }

        private sealed class RedesImportStats
        {
            public int Encontradas { get; set; }
            public int Importadas { get; set; }
            public int IgnoradasDuplicidade { get; set; }
            public int IgnoradasPlanoNaoEncontrado { get; set; }
        }
    }
}
