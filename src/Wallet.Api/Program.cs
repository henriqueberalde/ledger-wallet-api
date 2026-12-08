using Wallet.Api.Health;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHealthChecks();

var app = builder.Build();

app.MapHealthCheckEndpoints();

app.Run();
