using System.Text.Json;
using System.Text.Json.Serialization;
using DavandChad.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddMemoryCache();
builder.Services.AddHttpClient("fx", c => c.Timeout = TimeSpan.FromSeconds(10));
builder.Services.AddHttpClient("amadeus", c => c.Timeout = TimeSpan.FromSeconds(20));

builder.Services.AddSingleton<FxRateService>();
builder.Services.AddSingleton<CatalogService>();

// Live GDS fares when credentials exist, researched baseline otherwise.
builder.Services.AddSingleton<IFlightOfferProvider>(sp =>
{
    var config = sp.GetRequiredService<IConfiguration>();
    if (!AmadeusFlightOfferProvider.IsConfigured(config))
        return new CuratedFlightOfferProvider();

    return new AmadeusFlightOfferProvider(
        sp.GetRequiredService<IHttpClientFactory>(),
        sp.GetRequiredService<Microsoft.Extensions.Caching.Memory.IMemoryCache>(),
        config,
        sp.GetRequiredService<ILogger<AmadeusFlightOfferProvider>>());
});

builder.Services.ConfigureHttpJsonOptions(o =>
{
    o.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    o.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
});

// The Vite dev server runs on a different origin, and the phone hits the LAN IP.
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.SetIsOriginAllowed(_ => true).AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

app.UseCors();
app.UseDefaultFiles();
app.UseStaticFiles();

var api = app.MapGroup("/api");

api.MapGet("/health", (IFlightOfferProvider flights) => Results.Ok(new
{
    status = "ok",
    utc = DateTimeOffset.UtcNow,
    flightProvider = flights.Name,
    flightPricesAreLive = flights.IsLive
}));

api.MapGet("/currencies", () => Results.Ok(FxRateService.SupportedCurrencies));

api.MapGet("/fx", async (FxRateService fx, CancellationToken ct) =>
    Results.Ok(await fx.GetSnapshotAsync(ct)));

api.MapGet("/destinations", (CatalogService catalog) => Results.Ok(catalog.GetSummaries()));

api.MapGet("/destinations/{slug}", async (
    string slug,
    CatalogService catalog,
    CancellationToken ct,
    string? currency = "ZAR",
    int travellers = 1) =>
{
    var detail = await catalog.GetDetailAsync(slug, currency ?? "ZAR", travellers, ct);
    return detail is null ? Results.NotFound(new { error = $"Unknown destination '{slug}'." }) : Results.Ok(detail);
});

// Any non-API route is handled by the React router.
app.MapFallbackToFile("index.html");

app.Run();
