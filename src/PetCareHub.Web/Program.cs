using System.Text.Json;

// Front-end estático (HTML + Bootstrap + JavaScript) que consome a API própria.
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

var apiBaseUrl = app.Configuration["ApiBaseUrl"] ?? "http://localhost:5150";

// Endereço da API injetado no navegador (sem segredos).
app.MapGet("/config.js", () => Results.Text(
    $"window.PETCARE_API = {JsonSerializer.Serialize(apiBaseUrl.TrimEnd('/'))};",
    "application/javascript"));

app.UseDefaultFiles();
app.UseStaticFiles();

app.Run();
