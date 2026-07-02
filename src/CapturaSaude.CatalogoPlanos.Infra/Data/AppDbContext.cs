using CapturaSaude.CatalogoPlanos.Dominio;
using Microsoft.EntityFrameworkCore;

namespace CapturaSaude.CatalogoPlanos.Infra.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<ImportacaoSimulacao> Importacoes { get; set; } = null!;
        public DbSet<Operadora> Operadoras { get; set; } = null!;
        public DbSet<PlanoSaude> Planos { get; set; } = null!;
        public DbSet<FaixaPrecoPlano> Faixas { get; set; } = null!;
        public DbSet<RedeCredenciada> Redes { get; set; } = null!;
        public DbSet<LogImportacao> Logs { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<ImportacaoSimulacao>(b =>
            {
                b.HasKey(x => x.Id);
                b.Property(x => x.Url).IsRequired();
                b.Property(x => x.Token).IsRequired();
            });

            modelBuilder.Entity<Operadora>(b =>
            {
                b.HasKey(x => x.Id);
                b.HasOne(x => x.ImportacaoSimulacao).WithMany(i => i.Operadoras).HasForeignKey(x => x.ImportacaoSimulacaoId);
            });

            modelBuilder.Entity<PlanoSaude>(b =>
            {
                b.HasKey(x => x.Id);
                b.HasOne(x => x.Operadora).WithMany(o => o.Planos).HasForeignKey(x => x.OperadoraId);
            });

            modelBuilder.Entity<FaixaPrecoPlano>(b =>
            {
                b.HasKey(x => x.Id);
                b.HasOne(x => x.PlanoSaude).WithMany(p => p.Faixas).HasForeignKey(x => x.PlanoSaudeId);
            });

            modelBuilder.Entity<RedeCredenciada>(b =>
            {
                b.HasKey(x => x.Id);
                b.HasOne(x => x.PlanoSaude).WithMany(p => p.Redes).HasForeignKey(x => x.PlanoSaudeId);
            });

            modelBuilder.Entity<LogImportacao>(b =>
            {
                b.HasKey(x => x.Id);
                b.HasOne(x => x.ImportacaoSimulacao).WithMany(i => i.Logs).HasForeignKey(x => x.ImportacaoSimulacaoId);
            });
        }
    }
}
