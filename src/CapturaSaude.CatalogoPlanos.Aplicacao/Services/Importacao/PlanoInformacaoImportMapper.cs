using CapturaSaude.CatalogoPlanos.Dominio;
using CapturaSaude.CatalogoPlanos.Infra.Data;
using System.Text.Json;

namespace CapturaSaude.CatalogoPlanos.Aplicacao.Services.Importacao
{
    internal sealed class PlanoInformacaoImportMapper
    {
        private readonly AppDbContext _db;

        public PlanoInformacaoImportMapper(AppDbContext db)
        {
            _db = db;
        }

        public void MapInformacoesDoItem(
            List<PlanoSaude> planosDoItem,
            JsonElement item,
            HashSet<string> informacoesAdicionadas)
        {
            if (!ImportJsonHelper.TryGetObject(item, "info", out var infoEl))
                return;

            var ordem = 0;

            foreach (var infoProp in infoEl.EnumerateObject())
            {
                if (string.Equals(infoProp.Name, "infos_gerais", StringComparison.OrdinalIgnoreCase))
                {
                    MapInfosGerais(planosDoItem, infoProp.Value, informacoesAdicionadas, ref ordem);
                    continue;
                }

                MapInfoCategoria(
                    planosDoItem,
                    ImportJsonHelper.NormalizeCategoria(infoProp.Name),
                    infoProp.Value,
                    informacoesAdicionadas,
                    ref ordem);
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

                var categoria = ImportJsonHelper.NormalizeCategoria(
                    ImportJsonHelper.TryGetString(info, "tipo") ?? "Informacoes Gerais");
                var conteudo = ImportJsonHelper.TryGetString(info, "conteudo");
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
                    var conteudo = ImportJsonHelper.ExtractConteudoInformacao(item);
                    AddInformacaoPlanos(planosDoItem, categoria, conteudo, informacoesAdicionadas, ref ordem);
                }

                return;
            }

            AddInformacaoPlanos(
                planosDoItem,
                categoria,
                ImportJsonHelper.ExtractConteudoInformacao(value),
                informacoesAdicionadas,
                ref ordem);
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
                var key = $"{plano.Id:N}|{ImportJsonHelper.NormalizeKey(categoria)}|{ImportJsonHelper.NormalizeKey(conteudo)}";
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
    }
}
