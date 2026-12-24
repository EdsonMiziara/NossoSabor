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
app.Use((context, next) =>
{
    // Impede o navegador de tratar uma foto ou um JSON como outro tipo de arquivo.
    context.Response.Headers.XContentTypeOptions = "nosniff";
    return next(context);
});
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(); // documentação navegável em /scalar
}
else
    app.UseHsts();

app.UseHttpsRedirection();
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = context => context.Context.Response.Headers.CacheControl = "public, max-age=604800",
});

app.UseCors();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");

await app.Services.InitializeDatabaseAsync();

await app.RunAsync();
