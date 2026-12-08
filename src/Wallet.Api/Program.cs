using Wallet.Infrastructure;
using Wallet.Api.Health;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure();

var app = builder.Build();

app.MapHealthCheckEndpoints();

app.Run();
