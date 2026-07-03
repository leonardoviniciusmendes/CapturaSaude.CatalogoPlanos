using CapturaSaude.CatalogoPlanos.Aplicacao.Dtos.Redes;
using CapturaSaude.CatalogoPlanos.Dominio;
using CapturaSaude.CatalogoPlanos.Infra.Data;
using Microsoft.EntityFrameworkCore;

namespace CapturaSaude.CatalogoPlanos.Aplicacao.Services.Redes
{
    public sealed class RedeCredenciadaQueryService
    {
        private readonly AppDbContext _db;

        public RedeCredenciadaQueryService(AppDbContext db)
        {
            _db = db;
        }

        public async Task<PagedResult<RedeCredenciadaResponse>> ListarAsync(
            RedeCredenciadaQuery filtros,
            CancellationToken cancellationToken)
        {
            var page = Math.Max(filtros.Page, 1);
            var pageSize = Math.Clamp(filtros.PageSize, 1, 200);

            var query = AplicarFiltros(_db.Redes.AsNoTracking(), filtros);
            var total = await query.CountAsync(cancellationToken);

            var items = await query
                .OrderBy(r => r.Nome)
                .ThenBy(r => r.Cidade)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(r => ToResponse(r))
                .ToListAsync(cancellationToken);

            return new PagedResult<RedeCredenciadaResponse>(items, page, pageSize, total);
        }

        public async Task<RedeCredenciadaResponse?> ObterAsync(Guid id, CancellationToken cancellationToken)
        {
            return await _db.Redes
                .AsNoTracking()
                .Where(r => r.Id == id)
                .Select(r => ToResponse(r))
                .FirstOrDefaultAsync(cancellationToken);
        }

        private static IQueryable<RedeCredenciada> AplicarFiltros(
            IQueryable<RedeCredenciada> query,
            RedeCredenciadaQuery filtros)
        {
            if (!string.IsNullOrWhiteSpace(filtros.Nome))
                query = query.Where(r => r.Nome.Contains(filtros.Nome));

            if (filtros.Tipo.HasValue)
                query = query.Where(r => r.Tipo == filtros.Tipo.Value);

            if (!string.IsNullOrWhiteSpace(filtros.Estado))
                query = query.Where(r => r.Estado == filtros.Estado);

            if (!string.IsNullOrWhiteSpace(filtros.Cidade))
                query = query.Where(r => r.Cidade != null && r.Cidade.Contains(filtros.Cidade));

            if (!string.IsNullOrWhiteSpace(filtros.Bairro))
                query = query.Where(r => r.Bairro != null && r.Bairro.Contains(filtros.Bairro));

            if (!string.IsNullOrWhiteSpace(filtros.Zona))
                query = query.Where(r => r.Zona != null && r.Zona.Contains(filtros.Zona));

            if (!string.IsNullOrWhiteSpace(filtros.Cep))
                query = query.Where(r => r.Cep == filtros.Cep);

            if (filtros.PossuiCep.HasValue)
                query = filtros.PossuiCep.Value
                    ? query.Where(r => r.Cep != null && r.Cep != string.Empty)
                    : query.Where(r => r.Cep == null || r.Cep == string.Empty);

            if (filtros.GeocodingProcessado.HasValue)
                query = query.Where(r => r.GeocodingProcessado == filtros.GeocodingProcessado.Value);

            if (filtros.RevisaoManual.HasValue)
                query = query.Where(r => r.RevisaoManual == filtros.RevisaoManual.Value);

            if (!string.IsNullOrWhiteSpace(filtros.FonteGeocoding))
                query = query.Where(r => r.FonteGeocoding == filtros.FonteGeocoding);

            if (filtros.ScoreMinimo.HasValue)
                query = query.Where(r => r.ScoreGeocoding >= filtros.ScoreMinimo.Value);

            if (filtros.ScoreMaximo.HasValue)
                query = query.Where(r => r.ScoreGeocoding <= filtros.ScoreMaximo.Value);

            return query;
        }

        private static RedeCredenciadaResponse ToResponse(RedeCredenciada r)
        {
            return new RedeCredenciadaResponse(
                r.Id,
                r.Nome,
                r.Tipo,
                r.Estado,
                r.Cidade,
                r.Bairro,
                r.Zona,
                r.Cep,
                r.Endereco,
                r.Latitude,
                r.Longitude,
                r.Telefone,
                r.Atendimento,
                r.CodigoExterno,
                r.FonteGeocoding,
                r.ScoreGeocoding,
                r.RevisaoManual,
                r.GeocodingProcessado,
                r.GeocodingErro,
                r.DataGeocoding);
        }
    }
}
