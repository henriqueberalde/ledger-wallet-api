using Wallet.Api;
using Wallet.Api.Accounts;
using Wallet.Api.Errors;
using Wallet.Api.Health;
using Wallet.Application;
using Wallet.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure();
builder.Services.AddWalletApi();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages(UnsupportedMediaTypeStatusCodeWriter.WriteAsync);

app.MapHealthCheckEndpoints();
app.MapAccountEndpoints();

app.Run();
