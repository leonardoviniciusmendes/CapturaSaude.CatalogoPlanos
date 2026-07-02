using CapturaSaude.CatalogoPlanos.Dominio;
using CapturaSaude.CatalogoPlanos.Infra.Data;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace CapturaSaude.CatalogoPlanos.Aplicacao.Services.Importacao
{
    internal sealed class AdesaoImportMapper
    {
        private readonly AppDbContext _db;

        public AdesaoImportMapper(AppDbContext db)
        {
            _db = db;
        }

        public async Task<AdesaoImportResult> MapAsync(
            JsonElement root,
            string? modalidade,
            CancellationToken cancellationToken)
        {
            Administradora? administradora = null;
            Entidade? entidade = null;
            Profissao? profissao = null;

            if (!string.Equals(modalidade, "Adesão", StringComparison.OrdinalIgnoreCase))
                return new AdesaoImportResult(administradora, entidade, profissao);

            var administradoraNome = ExtractAdministradoraNome(root);
            var entidadeNome = ExtractEntidadeNome(root);

            if (!string.IsNullOrWhiteSpace(administradoraNome))
            {
                administradora = await _db.Administradoras
                    .FirstOrDefaultAsync(a => a.Nome == administradoraNome, cancellationToken);

                if (administradora == null)
                {
                    administradora = new Administradora { Nome = administradoraNome };
                    _db.Administradoras.Add(administradora);
                }
            }

            if (!string.IsNullOrWhiteSpace(entidadeNome))
            {
                entidade = await _db.Entidades
                    .FirstOrDefaultAsync(a => a.Nome == entidadeNome, cancellationToken);

                if (entidade == null)
                {
                    entidade = new Entidade { Nome = entidadeNome };
                    _db.Entidades.Add(entidade);
                }
            }

            await _db.SaveChangesAsync(cancellationToken);

            return new AdesaoImportResult(administradora, entidade, profissao);
        }

        private static string? ExtractAdministradoraNome(JsonElement root)
        {
            var operadoras = new List<JsonElement>();
            ImportJsonHelper.FindObjects(root, "operadora", operadoras);

            foreach (var operadoraEl in operadoras)
            {
                var administradoraNome = ImportJsonHelper.TryGetString(operadoraEl, "nome");
                if (string.IsNullOrWhiteSpace(administradoraNome))
                    continue;

                var match = Regex.Match(administradoraNome, @"\(([^)]+)\)");
                return match.Success ? match.Groups[1].Value : administradoraNome;
            }

            return null;
        }

        private static string? ExtractEntidadeNome(JsonElement root)
        {
            var entidades = new List<JsonElement>();
            ImportJsonHelper.FindObjects(root, "entidade", entidades);

            foreach (var entidadeEl in entidades)
            {
                var entidadeNome = ImportJsonHelper.TryGetString(entidadeEl, "nome");
                if (!string.IsNullOrWhiteSpace(entidadeNome))
                    return entidadeNome;
            }

            return null;
        }
    }

    internal sealed record AdesaoImportResult(
        Administradora? Administradora,
        Entidade? Entidade,
        Profissao? Profissao);
}
