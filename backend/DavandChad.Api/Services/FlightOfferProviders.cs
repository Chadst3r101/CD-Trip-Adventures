using System.Globalization;
using System.Net.Http.Headers;
using System.Text.Json;
using DavandChad.Api.Data;
using Microsoft.Extensions.Caching.Memory;

namespace DavandChad.Api.Services;

public interface IFlightOfferProvider
{
    string Name { get; }
    bool IsLive { get; }
    Task<IReadOnlyList<RawFlight>> GetOffersAsync(DestinationSeed seed, CancellationToken ct = default);
}

/// <summary>Serves the researched baseline fares shipped in <see cref="TravelCatalog"/>.</summary>
public sealed class CuratedFlightOfferProvider : IFlightOfferProvider
{
    public string Name => "Curated baseline (researched 2026-08-15)";
    public bool IsLive => false;

    public Task<IReadOnlyList<RawFlight>> GetOffersAsync(DestinationSeed seed, CancellationToken ct = default) =>
        Task.FromResult(seed.Flights);
}

/// <summary>
/// Real live fares from the Amadeus Self-Service API. Activates only when
/// AMADEUS_CLIENT_ID and AMADEUS_CLIENT_SECRET are set; otherwise the app never
/// constructs it. Any failure falls back to the curated baseline so the UI stays up.
/// </summary>
public sealed class AmadeusFlightOfferProvider(
    IHttpClientFactory httpClientFactory,
    IMemoryCache cache,
    IConfiguration config,
    ILogger<AmadeusFlightOfferProvider> logger) : IFlightOfferProvider
{
    private readonly string _baseUrl =
        config["AMADEUS_BASE_URL"] ?? "https://test.api.amadeus.com";

    public string Name => "Amadeus Self-Service (live)";
    public bool IsLive => true;

    public static bool IsConfigured(IConfiguration config) =>
        !string.IsNullOrWhiteSpace(config["AMADEUS_CLIENT_ID"]) &&
        !string.IsNullOrWhiteSpace(config["AMADEUS_CLIENT_SECRET"]);

    public async Task<IReadOnlyList<RawFlight>> GetOffersAsync(DestinationSeed seed, CancellationToken ct = default)
    {
        var cacheKey = $"amadeus:{seed.Slug}";
        if (cache.TryGetValue(cacheKey, out IReadOnlyList<RawFlight>? hit) && hit is not null)
            return hit;

        try
        {
            var offers = await FetchAsync(seed, ct);
            if (offers.Count == 0) return seed.Flights;

            cache.Set(cacheKey, offers, TimeSpan.FromMinutes(30));
            return offers;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Amadeus lookup failed for {Slug}; using curated baseline.", seed.Slug);
            return seed.Flights;
        }
    }

    private async Task<string> GetTokenAsync(CancellationToken ct)
    {
        if (cache.TryGetValue("amadeus:token", out string? token) && token is not null)
            return token;

        var client = httpClientFactory.CreateClient("amadeus");
        using var body = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "client_credentials",
            ["client_id"] = config["AMADEUS_CLIENT_ID"]!,
            ["client_secret"] = config["AMADEUS_CLIENT_SECRET"]!
        });

        using var res = await client.PostAsync($"{_baseUrl}/v1/security/oauth2/token", body, ct);
        res.EnsureSuccessStatusCode();

        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct));
        var access = doc.RootElement.GetProperty("access_token").GetString()!;
        var expires = doc.RootElement.GetProperty("expires_in").GetInt32();

        cache.Set("amadeus:token", access, TimeSpan.FromSeconds(Math.Max(60, expires - 60)));
        return access;
    }

    private async Task<IReadOnlyList<RawFlight>> FetchAsync(DestinationSeed seed, CancellationToken ct)
    {
        var destination = seed.Flights[0].DestinationCode;
        // Sample a typical trip: departing ~8 weeks out, returning 10 days later.
        var departure = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(56));
        var giveBack = departure.AddDays(10);

        var url = $"{_baseUrl}/v2/shopping/flight-offers" +
                  $"?originLocationCode={TravelCatalog.OriginAirport}" +
                  $"&destinationLocationCode={destination}" +
                  $"&departureDate={departure:yyyy-MM-dd}" +
                  $"&returnDate={giveBack:yyyy-MM-dd}" +
                  "&adults=1&currencyCode=ZAR&travelClass=ECONOMY&max=5";

        var client = httpClientFactory.CreateClient("amadeus");
        using var req = new HttpRequestMessage(HttpMethod.Get, url);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await GetTokenAsync(ct));

        using var res = await client.SendAsync(req, ct);
        res.EnsureSuccessStatusCode();

        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync(ct));
        var carriers = ReadCarrierNames(doc.RootElement);

        var results = new List<RawFlight>();
        var index = 0;

        foreach (var offer in doc.RootElement.GetProperty("data").EnumerateArray())
        {
            index++;
            var price = decimal.Parse(
                offer.GetProperty("price").GetProperty("grandTotal").GetString()!,
                CultureInfo.InvariantCulture);

            var outbound = offer.GetProperty("itineraries")[0];
            var segments = outbound.GetProperty("segments");
            var stops = segments.GetArrayLength() - 1;

            var carrierCode = segments[0].GetProperty("carrierCode").GetString()!;
            var airline = carriers.TryGetValue(carrierCode, out var n) ? Titleise(n) : carrierCode;

            var hops = new List<string> { TravelCatalog.OriginAirport };
            foreach (var s in segments.EnumerateArray())
                hops.Add(s.GetProperty("arrival").GetProperty("iataCode").GetString()!);

            var arrivalCode = hops[^1];

            results.Add(new RawFlight(
                Id: $"{seed.Slug}-live-{index}",
                Airline: airline,
                AirlineCode: carrierCode,
                DestinationCode: arrivalCode,
                DestinationAirport: seed.Flights[0].DestinationAirport,
                Stops: stops,
                Route: string.Join(" → ", hops),
                DurationLabel: FormatDuration(outbound.GetProperty("duration").GetString()),
                Amount: price,
                Currency: "ZAR",
                Source: "Amadeus live"));
        }

        return results.OrderBy(f => f.Amount).Take(5).ToList();
    }

    private static Dictionary<string, string> ReadCarrierNames(JsonElement root)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (root.TryGetProperty("dictionaries", out var dicts) &&
            dicts.TryGetProperty("carriers", out var carriers))
        {
            foreach (var c in carriers.EnumerateObject())
                map[c.Name] = c.Value.GetString() ?? c.Name;
        }
        return map;
    }

    /// <summary>Turns an ISO-8601 duration such as PT17H5M into "≈ 17h 05m".</summary>
    private static string FormatDuration(string? iso)
    {
        if (string.IsNullOrWhiteSpace(iso)) return "—";
        try
        {
            var span = System.Xml.XmlConvert.ToTimeSpan(iso);
            return $"≈ {(int)span.TotalHours}h {span.Minutes:00}m";
        }
        catch
        {
            return iso;
        }
    }

    private static string Titleise(string value) =>
        CultureInfo.InvariantCulture.TextInfo.ToTitleCase(value.ToLowerInvariant());
}
