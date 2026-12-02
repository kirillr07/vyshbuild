using Gateway.Clients;
using Gateway.Middleware;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();

var fileStoringUrl = builder.Configuration["Services:FileStoringUrl"]
    ?? throw new InvalidOperationException("Services:FileStoringUrl configuration is missing.");

var fileAnalysisUrl = builder.Configuration["Services:FileAnalysisUrl"]
    ?? throw new InvalidOperationException("Services:FileAnalysisUrl configuration is missing.");

builder.Services.AddHttpClient<IFileStoringClient, FileStoringClient>(client =>
{
    client.BaseAddress = new Uri(fileStoringUrl);
    client.Timeout = TimeSpan.FromSeconds(10);
});

builder.Services.AddHttpClient<IFileAnalysisClient, FileAnalysisClient>(client =>
{
    client.BaseAddress = new Uri(fileAnalysisUrl);
    client.Timeout = TimeSpan.FromSeconds(15);
});

var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapControllers();

app.Run();
