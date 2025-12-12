using ApiGateway.Clients;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var fileStorageBase = builder.Configuration["Services:FileStorage"] ?? "http://localhost:5001";
var fileAnalysisBase = builder.Configuration["Services:FileAnalysis"] ?? "http://localhost:5002";

builder.Services.AddHttpClient<IFileStorageClient, FileStorageClient>(client =>
{
    client.BaseAddress = new Uri(fileStorageBase);
});

builder.Services.AddHttpClient<IFileAnalysisClient, FileAnalysisClient>(client =>
{
    client.BaseAddress = new Uri(fileAnalysisBase);
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();
app.Run();
