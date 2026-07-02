using CapturaSaude.CatalogoPlanos.Aplicacao.Services;
using CapturaSaude.CatalogoPlanos.Infra.Data;
using CapturaSaude.CatalogoPlanos.Worker;
using Microsoft.EntityFrameworkCore;
using Pomelo.EntityFrameworkCore.MySql.Infrastructure;

var builder = Host.CreateDefaultBuilder(args)
    .ConfigureServices((ctx, services) =>
    {
        var conn = ctx.Configuration.GetConnectionString("Default") ?? "Server=localhost;Port=3319;Database=captura_saude_catalogo_planos;User=root;Password=ligado01;";
        services.AddDbContext<AppDbContext>(opt => opt.UseMySql(conn, new MySqlServerVersion(new Version(8,0,32))));
        services.AddHttpClient("simulador", c => c.DefaultRequestHeaders.Add("User-Agent", "CapturaSaude-Worker"));
        services.AddScoped<ImportService>();
        services.AddHostedService<WorkerService>();
    });

await builder.RunConsoleAsync();
