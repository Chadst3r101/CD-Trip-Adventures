using DavandChad.Api.Data;
using DavandChad.Api.Models;

namespace DavandChad.Api.Services;

public sealed class CatalogService(FxRateService fx, IFlightOfferProvider flightProvider)
{
    public const int MaxTravellers = 20;

    public IReadOnlyList<DestinationSummary> GetSummaries() =>
        TravelCatalog.All
            .Select(d => new DestinationSummary(
                d.Slug, d.Name, d.Country, d.Tagline, TravelCatalog.OriginAirport, d.HeroAccent))
            .ToList();

    public async Task<DestinationDetail?> GetDetailAsync(
        string slug, string currency, int travellers, CancellationToken ct = default)
    {
        var seed = TravelCatalog.Find(slug);
        if (seed is null) return null;

        var people = Math.Clamp(travellers, 1, MaxTravellers);
        var snapshot = await fx.GetSnapshotAsync(ct);
        var rawFlights = await flightProvider.GetOffersAsync(seed, ct);

        var flights = rawFlights
            .OrderBy(f => f.Amount / snapshot.Rates.GetValueOrDefault(f.Currency, 1m))
            .Take(5)
            .Select(f => new FlightOffer(
                f.Id, f.Airline, f.AirlineCode,
                TravelCatalog.OriginAirport, f.DestinationCode, f.DestinationAirport,
                f.Stops, f.Route, f.DurationLabel,
                CabinClass: "Economy",
                TripType: "Return",
                PricePerPerson: FxRateService.Convert(snapshot, f.Amount, f.Currency, currency),
                PriceTotal: FxRateService.Convert(snapshot, f.Amount * people, f.Currency, currency),
                PriceSource: f.Source,
                PricedOn: TravelCatalog.PricedOn))
            .ToList();

        var packages = seed.Packages
            .OrderBy(p => p.Amount / snapshot.Rates.GetValueOrDefault(p.Currency, 1m))
            .Take(5)
            .Select(p => new TourPackage(
                p.Id, p.Name, p.Operator, p.Nights, p.Highlights, p.FlightsIncluded,
                PricePerPerson: FxRateService.Convert(snapshot, p.Amount, p.Currency, currency),
                PriceTotal: FxRateService.Convert(snapshot, p.Amount * people, p.Currency, currency),
                PriceSource: p.Source,
                PricedOn: TravelCatalog.PricedOn))
            .ToList();

        var budget = BuildBudget(snapshot, flights, packages, people, currency);

        return new DestinationDetail(
            seed.Slug, seed.Name, seed.Country, seed.Tagline,
            TravelCatalog.OriginAirport, seed.HeroAccent,
            people, budget.EstimatedTripTotal.Currency,
            flights, seed.TopDestinations, packages, seed.Formula1, budget, snapshot);
    }

    private static BudgetEstimate BuildBudget(
        FxSnapshot snapshot,
        IReadOnlyList<FlightOffer> flights,
        IReadOnlyList<TourPackage> packages,
        int people,
        string currency)
    {
        var zero = FxRateService.Convert(snapshot, 0m, "ZAR", currency);

        var flightPer = flights.Count > 0 ? flights[0].PricePerPerson : zero;
        var flightTotal = flights.Count > 0 ? flights[0].PriceTotal : zero;
        var packPer = packages.Count > 0 ? packages[0].PricePerPerson : zero;
        var packTotal = packages.Count > 0 ? packages[0].PriceTotal : zero;

        var tripTotal = new Money(
            packTotal.Currency,
            flightTotal.Amount + packTotal.Amount,
            packTotal.SourceCurrency,
            flightTotal.SourceAmount + packTotal.SourceAmount);

        var label = people == 1 ? "1 traveller" : $"{people} travellers";

        return new BudgetEstimate(
            flightPer, flightTotal, packPer, packTotal, tripTotal,
            $"Cheapest return flight + cheapest tour package for {label}. Excludes visas, insurance and spending money.");
    }
}
