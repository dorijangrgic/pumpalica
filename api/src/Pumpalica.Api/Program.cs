using System.Globalization;
using FluentValidation;
using Pumpalica.Api;
using Pumpalica.Api.BackgroundJobs;
using Pumpalica.Api.Common;
using Pumpalica.Api.Features;
using Pumpalica.Application;
using Pumpalica.Infrastructure;
using Pumpalica.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;

ValidatorOptions.Global.LanguageManager.Culture = new CultureInfo("hr");

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration)
    .AddApi(builder.Configuration);

builder.Services.AddHostedService<WeekLifecycleWorker>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();

    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<PumpalicaDbContext>().Database.MigrateAsync();
}

app.UseHttpsRedirection();
app.UseCors(ApiServiceCollectionExtensions.CorsPolicy);
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new { status = "ok" })).AllowAnonymous();
app.MapPumpalicaEndpoints();

app.Run();
