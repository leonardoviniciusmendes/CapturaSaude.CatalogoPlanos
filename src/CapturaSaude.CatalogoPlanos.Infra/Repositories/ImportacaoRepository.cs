using CapturaSaude.CatalogoPlanos.Dominio;
using CapturaSaude.CatalogoPlanos.Infra.Data;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace CapturaSaude.CatalogoPlanos.Infra.Repositories
{
    public class ImportacaoRepository
    {
        private readonly AppDbContext _db;
        public ImportacaoRepository(AppDbContext db) { _db = db; }

        public async Task<ImportacaoSimulacao> AddAsync(ImportacaoSimulacao item)
        {
            _db.Importacoes.Add(item);
            await _db.SaveChangesAsync();
            return item;
        }

        public async Task<List<ImportacaoSimulacao>> GetAllAsync()
        {
            return await _db.Importacoes.AsNoTracking().ToListAsync();
        }

        public async Task<ImportacaoSimulacao?> GetByIdAsync(Guid id)
        {
            return await _db.Importacoes
                .Include(i => i.Operadoras)
                    .ThenInclude(o => o.Planos)
                        .ThenInclude(p => p.Faixas)
                .Include(i => i.Operadoras)
                    .ThenInclude(o => o.Planos)
                        .ThenInclude(p => p.Tabelas)
                .Include(i => i.Operadoras)
                    .ThenInclude(o => o.Planos)
                        .ThenInclude(p => p.Redes)
                .Include(i => i.Operadoras)
                    .ThenInclude(o => o.Planos)
                        .ThenInclude(p => p.Informacoes)
                .FirstOrDefaultAsync(i => i.Id == id);
        }

        public async Task<List<ImportacaoSimulacao>> GetPendingAsync()
        {
            return await _db.Importacoes.Where(i => i.Status == StatusImportacao.Pendente).ToListAsync();
        }

        public async Task UpdateAsync(ImportacaoSimulacao item)
        {
            _db.Importacoes.Update(item);
            await _db.SaveChangesAsync();
        }
    }
}
