using CapturaSaude.CatalogoPlanos.Api.Services;
using CapturaSaude.CatalogoPlanos.Aplicacao.Services;
using CapturaSaude.CatalogoPlanos.Aplicacao.Jobs;
using CapturaSaude.CatalogoPlanos.Aplicacao.Services.Geocoding;
using CapturaSaude.CatalogoPlanos.Aplicacao.Services.Redes;
using CapturaSaude.CatalogoPlanos.Infra.Data;
using Hangfire;
using Hangfire.MySql;
using Microsoft.EntityFrameworkCore;
using Pomelo.EntityFrameworkCore.MySql.Infrastructure;
using System.Transactions;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// configuration
var conn = builder.Configuration.GetConnectionString("Default") ?? "Server=localhost;Port=3319;Database=captura_saude_catalogo_planos;User=root;Password=ligado01;";
builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseMySql(conn, new MySqlServerVersion(new Version(8, 0, 32))));

builder.Services.AddHangfire(config => config
    .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
    .UseSimpleAssemblyNameTypeSerializer()
    .UseRecommendedSerializerSettings()
    .UseStorage(new MySqlStorage(conn, new MySqlStorageOptions
    {
        TransactionIsolationLevel = IsolationLevel.ReadCommitted,
        QueuePollInterval = TimeSpan.FromSeconds(15),
        PrepareSchemaIfNecessary = true,
        JobExpirationCheckInterval = TimeSpan.FromHours(1),
        CountersAggregateInterval = TimeSpan.FromMinutes(5),
        TransactionTimeout = TimeSpan.FromMinutes(1),
        TablesPrefix = "Hangfire"
    })));
builder.Services.AddHangfireServer();

builder.Services.AddHttpClient("simulador", c => { c.DefaultRequestHeaders.Add("User-Agent", "CapturaSaude-Client"); });
builder.Services.AddHttpClient<NominatimGeocodingProvider>(c =>
{
    var baseUrl = builder.Configuration["Geocoding:Nominatim:BaseUrl"] ?? "https://nominatim.openstreetmap.org";
    c.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
    c.DefaultRequestHeaders.UserAgent.ParseAdd("CapturaSaude-CatalogoPlanos/1.0");
});
builder.Services.AddHttpClient<MapsCoGeocodingProvider>(c =>
{
    c.BaseAddress = new Uri("https://geocode.maps.co/");
});
builder.Services.AddHttpClient<OpenCageGeocodingProvider>(c =>
{
    c.BaseAddress = new Uri("https://api.opencagedata.com/geocode/v1/");
});
builder.Services.AddHttpClient<CnesGeocodingProvider>();

builder.Services.AddScoped<ImportService>();
builder.Services.AddScoped<GeocodingQueryBuilder>();
builder.Services.AddScoped<IGeocodingProvider>(sp => sp.GetRequiredService<CnesGeocodingProvider>());
builder.Services.AddScoped<IGeocodingProvider>(sp => sp.GetRequiredService<NominatimGeocodingProvider>());
builder.Services.AddScoped<IGeocodingProvider>(sp => sp.GetRequiredService<MapsCoGeocodingProvider>());
builder.Services.AddScoped<IGeocodingProvider>(sp => sp.GetRequiredService<OpenCageGeocodingProvider>());
builder.Services.AddScoped<GeocodingOrchestratorService>();
builder.Services.AddScoped<EnriquecerRedeCredenciadaJob>();
builder.Services.AddScoped<HangfireJobScheduler>();
builder.Services.AddScoped<RedeHistoricoService>();
builder.Services.AddScoped<RedeCredenciadaQueryService>();
builder.Services.AddScoped<RedeCredenciadaLocalizacaoService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
}

using (var scope = app.Services.CreateScope())
{
    var scheduler = scope.ServiceProvider.GetRequiredService<HangfireJobScheduler>();
    scheduler.RegistrarJobs();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.UseHangfireDashboard("/hangfire");
app.MapControllers();

app.Run();
