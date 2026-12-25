export interface Money {
  currency: string;
  amount: number;
  sourceCurrency: string;
  sourceAmount: number;
}

export interface FlightOffer {
  id: string;
  airline: string;
  airlineCode: string;
  originCode: string;
  destinationCode: string;
  destinationAirport: string;
  stops: number;
  route: string;
  durationLabel: string;
  cabinClass: string;
  tripType: string;
  pricePerPerson: Money;
  priceTotal: Money;
  priceSource: string;
  pricedOn: string;
}

export interface TourDestination {
  rank: number;
  name: string;
  region: string;
  summary: string;
  bestFor: string;
}

export interface TourPackage {
  id: string;
  name: string;
  operator: string;
  nights: number;
  highlights: string;
  flightsIncluded: boolean;
  pricePerPerson: Money;
  priceTotal: Money;
  priceSource: string;
  pricedOn: string;
}

export interface F1Event {
  season: number;
  grandPrix: string;
  circuit: string;
  locality: string;
  startDate: string;
  endDate: string;
  status: string;
  note: string;
}

export interface F1Info {
  hostsRace: boolean;
  headline: string;
  events: F1Event[];
}

export interface FxSnapshot {
  baseCurrency: string;
  ratesDate: string;
  fetchedAtUtc: string;
  provider: string;
  isLive: boolean;
  rates: Record<string, number>;
}

export interface BudgetEstimate {
  cheapestFlightPerPerson: Money;
  cheapestFlightTotal: Money;
  cheapestPackagePerPerson: Money;
  cheapestPackageTotal: Money;
  estimatedTripTotal: Money;
  basis: string;
}

export interface DestinationSummary {
  slug: string;
  name: string;
  country: string;
  tagline: string;
  originAirport: string;
  heroAccent: string;
}

export interface DestinationDetail extends DestinationSummary {
  travellers: number;
  currency: string;
  flights: FlightOffer[];
  topDestinations: TourDestination[];
  packages: TourPackage[];
  formula1: F1Info;
  budget: BudgetEstimate;
  fx: FxSnapshot;
}

export interface CurrencyOption {
  code: string;
  name: string;
  symbol: string;
}

export interface HealthInfo {
  status: string;
  utc: string;
  flightProvider: string;
  flightPricesAreLive: boolean;
}
