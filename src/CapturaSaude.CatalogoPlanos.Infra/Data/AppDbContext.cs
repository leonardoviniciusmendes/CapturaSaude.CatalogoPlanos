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
        public DbSet<PlanoTabela> PlanoTabelas { get; set; } = null!;
        public DbSet<FaixaPrecoPlano> Faixas { get; set; } = null!;
        public DbSet<RedeCredenciada> Redes { get; set; } = null!;
        public DbSet<RedeAlteracaoHistorico> RedeAlteracaoHistoricos { get; set; } = null!;
        public DbSet<PlanoInformacao> PlanoInformacoes { get; set; } = null!;
        public DbSet<LogImportacao> Logs { get; set; } = null!;
        public DbSet<Profissao> Profissoes { get; set; } = null!;
        public DbSet<Administradora> Administradoras { get; set; } = null!;
        public DbSet<Entidade> Entidades  { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Profissao>(b =>
            {
                b.HasKey(x => x.Id);
                b.Property(x => x.Nome).IsRequired();
            });

            modelBuilder.Entity<Administradora>(b =>
            {
                b.HasKey(x => x.Id);
                b.Property(x => x.Nome).IsRequired();
            });

            modelBuilder.Entity<Entidade>(b =>
            {
                b.HasKey(x => x.Id);
                b.Property(x => x.Nome).IsRequired();
            });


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
                b.HasIndex(x => x.CodigoExterno);
            });

            modelBuilder.Entity<FaixaPrecoPlano>(b =>
            {
                b.HasKey(x => x.Id);
                b.HasOne(x => x.PlanoSaude).WithMany(p => p.Faixas).HasForeignKey(x => x.PlanoSaudeId);
                b.HasOne(x => x.PlanoTabela).WithMany(p => p.Faixas).HasForeignKey(x => x.PlanoTabelaId);
                b.Property(x => x.Preco).HasPrecision(18, 2);
            });

            modelBuilder.Entity<PlanoTabela>(b =>
            {
                b.HasKey(x => x.Id);
                b.HasOne(x => x.PlanoSaude).WithMany(p => p.Tabelas).HasForeignKey(x => x.PlanoSaudeId);
                b.HasIndex(x => x.CodigoExterno);
            });

            modelBuilder.Entity<RedeCredenciada>(b =>
            {
                b.HasKey(x => x.Id);
                b.HasOne(x => x.PlanoSaude).WithMany(p => p.Redes).HasForeignKey(x => x.PlanoSaudeId);
                b.HasIndex(x => x.CodigoExterno);
                b.Property(x => x.Score).HasPrecision(18, 2);
                b.Property(x => x.Latitude).HasPrecision(10, 7);
                b.Property(x => x.Longitude).HasPrecision(10, 7);
                b.Property(x => x.ScoreGeocoding).HasPrecision(5, 2);
                b.HasIndex(x => x.GeocodingProcessado);
                b.HasIndex(x => x.RevisaoManual);
            });

            modelBuilder.Entity<RedeAlteracaoHistorico>(b =>
            {
                b.HasKey(x => x.Id);
                b.Property(x => x.Campo).IsRequired();
                b.Property(x => x.OrigemAlteracao).IsRequired();
                b.HasIndex(x => x.RedeCredenciadaId);
                b.HasOne(x => x.RedeCredenciada)
                    .WithMany(x => x.HistoricoAlteracoes)
                    .HasForeignKey(x => x.RedeCredenciadaId);
            });

            modelBuilder.Entity<PlanoInformacao>(b =>
            {
                b.HasKey(x => x.Id);
                b.Property(x => x.Categoria).IsRequired();
                b.Property(x => x.Conteudo).IsRequired();
                b.HasOne(x => x.PlanoSaude).WithMany(p => p.Informacoes).HasForeignKey(x => x.PlanoSaudeId);
            });

            modelBuilder.Entity<LogImportacao>(b =>
            {
                b.HasKey(x => x.Id);
                b.HasOne(x => x.ImportacaoSimulacao).WithMany(i => i.Logs).HasForeignKey(x => x.ImportacaoSimulacaoId);
            });
        }
    }
}
