using System.Text.Json;
using DavandChad.Api.Models;
using Microsoft.Extensions.Caching.Memory;

namespace DavandChad.Api.Services;

/// <summary>
/// Fetches live ZAR-based exchange rates. Primary source is Frankfurter (ECB reference
/// rates, no API key); open.er-api.com is the fallback. If both are unreachable the
/// service degrades to a pinned table so the app still renders — flagged via IsLive=false.
/// </summary>
public sealed class FxRateService(
    IHttpClientFactory httpClientFactory,
    IMemoryCache cache,
    ILogger<FxRateService> logger)
{
    private const string CacheKey = "fx:zar";
    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(10);

    /// <summary>Currencies offered in the UI switcher. All are ECB-published.</summary>
    public static readonly IReadOnlyList<CurrencyOption> SupportedCurrencies =
    [
        new("ZAR", "South African Rand", "R"),
        new("USD", "US Dollar", "$"),
        new("EUR", "Euro", "€"),
        new("GBP", "British Pound", "£"),
        new("JPY", "Japanese Yen", "¥"),
        new("AUD", "Australian Dollar", "A$"),
        new("CAD", "Canadian Dollar", "C$"),
        new("CHF", "Swiss Franc", "CHF"),
        new("SGD", "Singapore Dollar", "S$"),
        new("NZD", "New Zealand Dollar", "NZ$")
    ];

    private static readonly string[] Wanted =
        SupportedCurrencies.Where(c => c.Code != "ZAR").Select(c => c.Code).ToArray();

    /// <summary>Last-resort rates (units of X per 1 ZAR), captured 2026-08-14 from ECB.</summary>
    private static readonly Dictionary<string, decimal> PinnedRates = new()
    {
        ["ZAR"] = 1m,
        ["USD"] = 0.06186m,
        ["EUR"] = 0.05348m,
        ["GBP"] = 0.04570m,
        ["JPY"] = 9.83700m,
        ["AUD"] = 0.09340m,
        ["CAD"] = 0.08470m,
        ["CHF"] = 0.04980m,
        ["SGD"] = 0.07930m,
        ["NZD"] = 0.10240m
    };

    public async Task<FxSnapshot> GetSnapshotAsync(CancellationToken ct = default)
    {
        if (cache.TryGetValue(CacheKey, out FxSnapshot? cached) && cached is not null)
            return cached;

        var snapshot = await FetchFrankfurterAsync(ct)
                       ?? await FetchOpenErApiAsync(ct)
                       ?? Pinned();

        // Only cache successful live pulls for the full TTL; retry failures sooner.
        cache.Set(CacheKey, snapshot, snapshot.IsLive ? CacheTtl : TimeSpan.FromMinutes(1));
        return snapshot;
    }

    private static FxSnapshot Pinned() => new(
        "ZAR",
        new DateOnly(2026, 8, 14),
        DateTimeOffset.UtcNow,
        "pinned-fallback",
        IsLive: false,
        PinnedRates);

    private async Task<FxSnapshot?> FetchFrankfurterAsync(CancellationToken ct)
    {
        try
        {
            var client = httpClientFactory.CreateClient("fx");
            var url = $"https://api.frankfurter.dev/v1/latest?base=ZAR&symbols={string.Join(',', Wanted)}";
            using var doc = JsonDocument.Parse(await client.GetStringAsync(url, ct));
            var root = doc.RootElement;

            var rates = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase) { ["ZAR"] = 1m };
            foreach (var p in root.GetProperty("rates").EnumerateObject())
                rates[p.Name] = p.Value.GetDecimal();

            if (rates.Count <= 1) return null;

            var date = DateOnly.Parse(root.GetProperty("date").GetString()!);
            return new FxSnapshot("ZAR", date, DateTimeOffset.UtcNow, "frankfurter.dev (ECB)", true, rates);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Frankfurter FX fetch failed; trying fallback provider.");
            return null;
        }
    }

    private async Task<FxSnapshot?> FetchOpenErApiAsync(CancellationToken ct)
    {
        try
        {
            var client = httpClientFactory.CreateClient("fx");
            using var doc = JsonDocument.Parse(
                await client.GetStringAsync("https://open.er-api.com/v6/latest/ZAR", ct));
            var root = doc.RootElement;

            if (root.GetProperty("result").GetString() != "success") return null;

            var all = root.GetProperty("rates");
            var rates = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase) { ["ZAR"] = 1m };
            foreach (var code in Wanted)
                if (all.TryGetProperty(code, out var v))
                    rates[code] = v.GetDecimal();

            if (rates.Count <= 1) return null;

            var updated = DateTimeOffset.FromUnixTimeSeconds(root.GetProperty("time_last_update_unix").GetInt64());
            return new FxSnapshot("ZAR", DateOnly.FromDateTime(updated.UtcDateTime), DateTimeOffset.UtcNow,
                "open.er-api.com", true, rates);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "open.er-api.com FX fetch failed; using pinned rates.");
            return null;
        }
    }

    /// <summary>Converts an amount between any two supported currencies via ZAR.</summary>
    public static Money Convert(FxSnapshot fx, decimal amount, string from, string to)
    {
        var target = Normalise(fx, to);
        var source = Normalise(fx, from);

        var inZar = amount / fx.Rates[source];
        var converted = inZar * fx.Rates[target];

        return new Money(target, Round(converted, target), source, amount);
    }

    private static string Normalise(FxSnapshot fx, string code)
    {
        var upper = (code ?? "ZAR").Trim().ToUpperInvariant();
        return fx.Rates.ContainsKey(upper) ? upper : "ZAR";
    }

    /// <summary>JPY has no minor unit, so it rounds to whole yen; everything else to 2dp.</summary>
    private static decimal Round(decimal value, string currency) =>
        currency == "JPY"
            ? Math.Round(value, 0, MidpointRounding.AwayFromZero)
            : Math.Round(value, 2, MidpointRounding.AwayFromZero);
}
