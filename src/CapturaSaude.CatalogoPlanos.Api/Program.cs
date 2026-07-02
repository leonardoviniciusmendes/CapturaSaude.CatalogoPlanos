using CapturaSaude.CatalogoPlanos.Aplicacao.Services;
using CapturaSaude.CatalogoPlanos.Infra.Data;
using Microsoft.EntityFrameworkCore;
using Pomelo.EntityFrameworkCore.MySql.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// configuration
var conn = builder.Configuration.GetConnectionString("Default") ?? "Server=localhost;Port=3319;Database=captura_saude_catalogo_planos;User=root;Password=ligado01;";
builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseMySql(conn, new MySqlServerVersion(new Version(8, 0, 32))));

builder.Services.AddHttpClient("simulador", c => { c.DefaultRequestHeaders.Add("User-Agent", "CapturaSaude-Client"); });

builder.Services.AddScoped<ImportService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();
