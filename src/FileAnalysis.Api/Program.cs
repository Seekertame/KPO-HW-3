using FileAnalysis.Api.Data;
using FileAnalysis.Api.Services;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Net.Sockets;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var cs = builder.Configuration.GetConnectionString("Default")
         ?? "Host=localhost;Port=5432;Database=antiplag;Username=postgres;Password=postgres";
builder.Services.AddDbContext<AntiplagDbContext>(o => o.UseNpgsql(cs));

builder.Services.Configure<AnalysisOptions>(builder.Configuration.GetSection("Analysis"));

builder.Services.AddHttpClient("filestorage", client =>
{
    var baseUrl = builder.Configuration["Services:FileStorage"] ?? "http://localhost:5001";
    client.BaseAddress = new Uri(baseUrl);
});

builder.Services.AddScoped<IWorkAnalyzer, WorkAnalyzer>();
builder.Services.AddScoped<IWordCloudService, QuickChartWordCloudService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AntiplagDbContext>();

    const int retries = 15;
    for (var i = 1; i <= retries; i++)
    {
        try
        {
            db.Database.Migrate();
            break;
        }
        catch (Exception ex) when (ex is NpgsqlException || ex.InnerException is SocketException)
        {
            if (i == retries) throw;
            Console.WriteLine($"[MIGRATE] Postgres not ready yet (try {i}/{retries}): {ex.Message}");
            Thread.Sleep(2000);
        }
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();
app.Run();
