using Wallet.Api.Health;
using Wallet.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure();

var app = builder.Build();

app.MapHealthCheckEndpoints();

app.Run();
