using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CapturaSaude.CatalogoPlanos.Infra.Data
{
    public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
    {
        private const string DefaultConnectionString =
            "Server=localhost;Port=3319;Database=captura_saude_catalogo_planos;User=root;Password=ligado01;";

        public AppDbContext CreateDbContext(string[] args)
        {
            var connectionString =
                Environment.GetEnvironmentVariable("ConnectionStrings__Default") ??
                Environment.GetEnvironmentVariable("CATALOGO_PLANOS_CONNECTION_STRING") ??
                DefaultConnectionString;

            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseMySql(connectionString, new MySqlServerVersion(new Version(8, 0, 32)))
                .Options;

            return new AppDbContext(options);
        }
    }
}
