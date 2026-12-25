namespace DavandChad.Api.Models;

/// <summary>A money amount rendered in the currency the caller asked for.</summary>
public record Money(string Currency, decimal Amount, string SourceCurrency, decimal SourceAmount);

public record FlightOffer(
    string Id,
    string Airline,
    string AirlineCode,
    string OriginCode,
    string DestinationCode,
    string DestinationAirport,
    int Stops,
    string Route,
    string DurationLabel,
    string CabinClass,
    string TripType,
    Money PricePerPerson,
    Money PriceTotal,
    string PriceSource,
    DateOnly PricedOn);

public record TourDestination(
    int Rank,
    string Name,
    string Region,
    string Summary,
    string BestFor);

public record TourPackage(
    string Id,
    string Name,
    string Operator,
    int Nights,
    string Highlights,
    bool FlightsIncluded,
    Money PricePerPerson,
    Money PriceTotal,
    string PriceSource,
    DateOnly PricedOn);

public record F1Event(
    int Season,
    string GrandPrix,
    string Circuit,
    string Locality,
    string StartDate,
    string EndDate,
    string Status,
    string Note);

public record F1Info(bool HostsRace, string Headline, IReadOnlyList<F1Event> Events);

public record FxSnapshot(
    string BaseCurrency,
    DateOnly RatesDate,
    DateTimeOffset FetchedAtUtc,
    string Provider,
    bool IsLive,
    IReadOnlyDictionary<string, decimal> Rates);

public record CurrencyOption(string Code, string Name, string Symbol);

public record DestinationSummary(
    string Slug,
    string Name,
    string Country,
    string Tagline,
    string OriginAirport,
    string HeroAccent);

public record DestinationDetail(
    string Slug,
    string Name,
    string Country,
    string Tagline,
    string OriginAirport,
    string HeroAccent,
    int Travellers,
    string Currency,
    IReadOnlyList<FlightOffer> Flights,
    IReadOnlyList<TourDestination> TopDestinations,
    IReadOnlyList<TourPackage> Packages,
    F1Info Formula1,
    BudgetEstimate Budget,
    FxSnapshot Fx);

public record BudgetEstimate(
    Money CheapestFlightPerPerson,
    Money CheapestFlightTotal,
    Money CheapestPackagePerPerson,
    Money CheapestPackageTotal,
    Money EstimatedTripTotal,
    string Basis);
