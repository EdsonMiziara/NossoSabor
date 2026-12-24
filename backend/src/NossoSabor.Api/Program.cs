using Microsoft.AspNetCore.StaticFiles;
using NossoSabor.Api.Web;
using NossoSabor.Application;
using NossoSabor.Infrastructure;
using NossoSabor.Infrastructure.Persistence.Seeding;
using NossoSabor.Infrastructure.Storage;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration)
    .AddWebApi(builder.Configuration);

// Uploads locais ficam em wwwroot/uploads, a não ser que Storage:Local:RootPath aponte para outra pasta.
builder.Services.PostConfigure<StorageOptions>(o =>
{
    if (string.IsNullOrWhiteSpace(o.Local.RootPath))
        o.Local.RootPath = Path.Combine(builder.Environment.WebRootPath, "uploads");
});

var app = builder.Build();

app.UseForwardedHeaders();
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(); // documentação navegável em /scalar
}
else
    app.UseHsts();

app.UseHttpsRedirection();
app.UseStaticFiles(new StaticFileOptions { OnPrepareResponse = CacheForAWeek });
app.UseLocalUploads(CacheForAWeek);

app.UseCors();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");

await app.Services.InitializeDatabaseAsync();

await app.RunAsync();

static void CacheForAWeek(StaticFileResponseContext context) =>
    context.Context.Response.Headers.CacheControl = "public, max-age=604800";
