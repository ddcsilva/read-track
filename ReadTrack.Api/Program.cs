using Microsoft.AspNetCore.Mvc.Formatters;
using Microsoft.EntityFrameworkCore;
using NLog.Extensions.Logging;
using ReadTrack.Api.Extensions;
using ReadTrack.Api.Handlers;
using ReadTrack.Presentation;
using ReadTrack.Repository;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);

builder.Logging.ClearProviders().AddNLog();
builder.Services.AddCatalog();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddControllers(options => options.OutputFormatters.RemoveType<StringOutputFormatter>())
    .AddApplicationPart(typeof(AssemblyReference).Assembly);
builder.Services.AddCatalogDocumentation();

var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.Use(async (context, next) =>
{
    context.Response.Headers.XContentTypeOptions = "nosniff";
    context.Response.Headers.XFrameOptions = "DENY";
    await next(context);
});

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<RepositoryContext>();
    if (db.Database.IsSqlite())
        await db.Database.EnsureCreatedAsync();
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options => options.WithTitle("ReadTrack | API")
        .HideDeveloperTools().HideOpenInAiLinks().DisableTelemetry().DisableAgent().DisableDefaultFonts());
    app.MapGet("/", () => Results.Redirect("/scalar/")).ExcludeFromDescription();
}
else
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.MapControllers();
app.Run();

public partial class Program;
