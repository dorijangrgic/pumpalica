using FluentValidation;
using Pumpalica.Api.Features;
using Pumpalica.Api.Http;
using Pumpalica.Api.Infrastructure;
using Pumpalica.Api.Infrastructure.Persistence;
using Scalar.AspNetCore;
using System.Globalization;

ValidatorOptions.Global.LanguageManager.Culture = new CultureInfo("hr");

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddApi(builder.Configuration)
    .AddInfrastructure(builder.Configuration)
    .AddFeatures();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

await app.MigrateDatabaseAsync();

app.UseHttpsRedirection();
app.UseCors(ApiSetup.CorsPolicy);
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new { status = "ok" })).AllowAnonymous();
app.MapFeatureEndpoints();

app.Run();
