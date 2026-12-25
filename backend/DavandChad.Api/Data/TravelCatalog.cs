using DavandChad.Api.Models;

namespace DavandChad.Api.Data;

/// <summary>A fare as researched, stored in its source currency with the date it was captured.</summary>
public record RawFlight(
    string Id, string Airline, string AirlineCode, string DestinationCode, string DestinationAirport,
    int Stops, string Route, string DurationLabel, decimal Amount, string Currency, string Source);

public record RawPackage(
    string Id, string Name, string Operator, int Nights, string Highlights,
    bool FlightsIncluded, decimal Amount, string Currency, string Source);

public record DestinationSeed(
    string Slug, string Name, string Country, string Tagline, string HeroAccent,
    IReadOnlyList<RawFlight> Flights,
    IReadOnlyList<TourDestination> TopDestinations,
    IReadOnlyList<RawPackage> Packages,
    F1Info Formula1);

/// <summary>
/// Curated baseline catalogue. Fares and package prices were researched on 2026-08-15 from
/// public aggregators (Skyscanner / momondo / Cheapflights / operator sites) for return economy
/// travel from Cape Town International (CPT). They are indicative baselines, not live inventory —
/// swap in a real GDS by registering an alternative IFlightOfferProvider.
/// </summary>
public static class TravelCatalog
{
    public const string OriginAirport = "CPT";
    public static readonly DateOnly PricedOn = new(2026, 8, 15);

    public static IReadOnlyList<DestinationSeed> All { get; } = [Portugal, Japan, Durban];

    public static DestinationSeed? Find(string slug) =>
        All.FirstOrDefault(d => string.Equals(d.Slug, slug, StringComparison.OrdinalIgnoreCase));

    // ---------------------------------------------------------------- Portugal

    private static DestinationSeed Portugal => new(
        "portugal", "Portugal", "Portugal",
        "Atlantic coastline, tiled cities and the cheapest long-haul Europe run out of Cape Town.",
        "#9fb6c8",
        Flights:
        [
            new("pt-1", "TAAG Angola Airlines", "DT", "LIS", "Lisbon Humberto Delgado", 1,
                "CPT → Luanda (LAD) → LIS", "≈ 17h 05m", 8062m, "ZAR", "Cheapflights.co.za"),
            new("pt-2", "TAP Air Portugal", "TP", "LIS", "Lisbon Humberto Delgado", 1,
                "CPT → Johannesburg (JNB) → LIS", "≈ 18h 40m", 8784m, "ZAR", "momondo.co.za"),
            new("pt-3", "Turkish Airlines", "TK", "LIS", "Lisbon Humberto Delgado", 1,
                "CPT → Istanbul (IST) → LIS", "≈ 21h 15m", 9640m, "ZAR", "Skyscanner.co.za"),
            new("pt-4", "Emirates", "EK", "LIS", "Lisbon Humberto Delgado", 1,
                "CPT → Dubai (DXB) → LIS", "≈ 22h 30m", 10096m, "ZAR", "Skyscanner.co.za"),
            new("pt-5", "Air France", "AF", "LIS", "Lisbon Humberto Delgado", 1,
                "CPT → Paris (CDG) → LIS", "≈ 19h 50m", 10455m, "ZAR", "airfrance.co.za")
        ],
        TopDestinations:
        [
            new(1, "Lisbon", "Lisbon Region", "Hilltop miradouros, Alfama fado bars and Belém's riverside monuments.", "City walking + nightlife"),
            new(2, "Porto", "Norte", "Ribeira's stacked riverfront and the port lodges across in Vila Nova de Gaia.", "Wine + architecture"),
            new(3, "Sintra", "Lisbon Region", "Pena Palace and Quinta da Regaleira in misty forested hills.", "Day trip from Lisbon"),
            new(4, "Lagos & the Algarve", "Algarve", "Golden cliffs, sea caves and the Ponta da Piedade grottoes.", "Beaches + boat tours"),
            new(5, "Madeira", "Madeira", "Levada hikes, Funchal's markets and volcanic swimming pools at Porto Moniz.", "Hiking + subtropical scenery"),
            new(6, "Douro Valley", "Norte", "Terraced vineyards along the river, best seen by train or slow boat.", "Wine tasting"),
            new(7, "Évora", "Alentejo", "Roman temple, medieval walls and the unsettling Chapel of Bones.", "History"),
            new(8, "Óbidos", "Centro", "Whitewashed walled village famous for cherry liqueur served in chocolate cups.", "Half-day charm"),
            new(9, "São Miguel, Azores", "Azores", "Crater lakes at Sete Cidades, hot springs and whale watching.", "Nature + volcanoes"),
            new(10, "Coimbra", "Centro", "Portugal's ancient university town and its gilded Joanina Library.", "Culture on a budget")
        ],
        Packages:
        [
            new("pt-p1", "Lisbon & Sintra City Break", "TourRadar", 4,
                "3★ central Lisbon stay, Sintra day tour, Belém walking tour", false, 389m, "EUR", "TourRadar"),
            new("pt-p2", "Porto & Douro Valley Short Break", "TourRadar", 4,
                "Porto old town, port lodge tasting, Douro river cruise", false, 455m, "EUR", "TourRadar"),
            new("pt-p3", "Lisbon, Porto & Algarve Highlights", "TourRadar", 6,
                "Three-city rail itinerary with Lagos coastal boat trip", false, 649m, "EUR", "TourRadar"),
            new("pt-p4", "Portugal Explorer", "Expat Explore", 7,
                "Coach tour: Lisbon, Óbidos, Coimbra, Porto, Douro", false, 795m, "EUR", "Expat Explore"),
            new("pt-p5", "Portugal on a Shoestring", "G Adventures", 7,
                "Small-group budget trip, hostels and local transport", false, 899m, "EUR", "G Adventures")
        ],
        Formula1: new F1Info(
            HostsRace: true,
            Headline: "Portugal is back on the F1 calendar from 2027 at Portimão.",
            Events:
            [
                new(2026, "No Portuguese Grand Prix", "—", "—", "", "", "Not scheduled",
                    "Portugal does not appear on the 2026 F1 calendar. The next race is 2027."),
                new(2027, "Portuguese Grand Prix", "Autódromo Internacional do Algarve", "Portimão, Algarve",
                    "", "", "Confirmed – date TBA",
                    "F1 confirmed a two-year deal (2027 and 2028) replacing the Dutch GP. The exact race weekend has not been published yet."),
                new(2028, "Portuguese Grand Prix", "Autódromo Internacional do Algarve", "Portimão, Algarve",
                    "", "", "Confirmed – date TBA",
                    "Second year of the announced Portimão deal.")
            ])
    );

    // ------------------------------------------------------------------- Japan

    private static DestinationSeed Japan => new(
        "japan", "Japan", "Japan",
        "Bullet trains, temple towns and Suzuka — the long haul that rewards planning.",
        "#c8cdd6",
        Flights:
        [
            new("jp-1", "Ethiopian Airlines", "ET", "NRT", "Tokyo Narita", 1,
                "CPT → Addis Ababa (ADD) → NRT", "≈ 24h 10m", 13505m, "ZAR", "Skyscanner.co.za"),
            new("jp-2", "Emirates", "EK", "HND", "Tokyo Haneda", 1,
                "CPT → Dubai (DXB) → HND", "≈ 25h 05m", 15240m, "ZAR", "momondo.co.za"),
            new("jp-3", "Qatar Airways", "QR", "HND", "Tokyo Haneda", 1,
                "CPT → Doha (DOH) → HND", "≈ 24h 45m", 15980m, "ZAR", "Cheapflights.co.za"),
            new("jp-4", "Singapore Airlines", "SQ", "NRT", "Tokyo Narita", 1,
                "CPT → Singapore (SIN) → NRT", "≈ 26h 20m", 16890m, "ZAR", "Skyscanner.co.za"),
            new("jp-5", "Cathay Pacific", "CX", "NRT", "Tokyo Narita", 1,
                "CPT → Hong Kong (HKG) → NRT", "≈ 27h 00m", 17160m, "ZAR", "momondo.co.za")
        ],
        TopDestinations:
        [
            new(1, "Tokyo", "Kantō", "Shibuya, Shinjuku and Asakusa — the whole spectrum in one city.", "First-timers"),
            new(2, "Kyoto", "Kansai", "Fushimi Inari's torii tunnels, Arashiyama bamboo and 1,600 temples.", "Culture + shrines"),
            new(3, "Osaka", "Kansai", "Dōtonbori neon and the country's best cheap street food.", "Food"),
            new(4, "Hakone & Mt Fuji", "Chūbu", "Onsen ryokan, Lake Ashi cruises and Fuji views on a clear day.", "Hot springs"),
            new(5, "Hiroshima & Miyajima", "Chūgoku", "Peace Memorial Park and the floating torii gate at Itsukushima.", "History"),
            new(6, "Nara", "Kansai", "Free-roaming deer and the giant bronze Buddha at Tōdai-ji.", "Easy day trip"),
            new(7, "Hokkaido (Sapporo)", "Hokkaidō", "Powder snow in winter, lavender fields and seafood in summer.", "Skiing + nature"),
            new(8, "Okinawa", "Kyūshū-Okinawa", "Subtropical reefs, white sand and a distinct Ryūkyū culture.", "Beaches"),
            new(9, "Kanazawa", "Chūbu", "Kenroku-en garden and a preserved samurai and geisha district.", "Crowd-free culture"),
            new(10, "Nikkō", "Kantō", "Ornate Tōshō-gū shrine set among cedar forest and waterfalls.", "Day trip from Tokyo")
        ],
        Packages:
        [
            new("jp-p1", "Tokyo Discovery Short Stay", "Klook", 4,
                "Tokyo hotel, Skytree entry, Mt Fuji day tour", false, 78000m, "JPY", "Klook"),
            new("jp-p2", "Golden Route Express", "TourRadar", 5,
                "Tokyo → Hakone → Kyoto with shinkansen rail pass", false, 112000m, "JPY", "TourRadar"),
            new("jp-p3", "Japan on a Shoestring", "G Adventures", 9,
                "Budget small-group: Tokyo, Hakone, Kyoto, Hiroshima, Osaka", false, 186000m, "JPY", "G Adventures"),
            new("jp-p4", "Classic Japan", "Intrepid Travel", 9,
                "Tokyo, Kyoto, Nara, Osaka with ryokan night and local guides", false, 235000m, "JPY", "Intrepid Travel"),
            new("jp-p5", "Cherry Blossom Highlights", "TourRadar", 10,
                "Peak-season sakura itinerary across Honshū", false, 298000m, "JPY", "TourRadar")
        ],
        Formula1: new F1Info(
            HostsRace: true,
            Headline: "Suzuka hosts the Japanese Grand Prix — the 2026 race has already run.",
            Events:
            [
                new(2026, "Japanese Grand Prix", "Suzuka International Racing Course", "Suzuka, Mie",
                    "2026-03-27", "2026-03-29", "Completed",
                    "Round 3 of the 2026 season. Race day was Sunday 29 March 2026, 14:00 local."),
                new(2027, "Japanese Grand Prix", "Suzuka International Racing Course", "Suzuka, Mie",
                    "2027-03-26", "2027-03-28", "Provisional",
                    "Widely listed by ticket agents as 26–28 March 2027, but the 2027 calendar is not yet officially confirmed and may shift to April.")
            ])
    );

    // ------------------------------------------------------------------ Durban

    private static DestinationSeed Durban => new(
        "durban", "Durban", "South Africa",
        "Warm Indian Ocean, curry country and the Drakensberg two hours inland — the cheap one.",
        "#b9c4b0",
        Flights:
        [
            new("dur-1", "FlySafair", "FA", "DUR", "King Shaka International", 0,
                "CPT → DUR direct", "≈ 2h 00m", 1649m, "ZAR", "momondo (72h low)"),
            new("dur-2", "LIFT", "GE", "DUR", "King Shaka International", 0,
                "CPT → DUR direct", "≈ 2h 00m", 2005m, "ZAR", "Google Flights"),
            new("dur-3", "Airlink", "4Z", "DUR", "King Shaka International", 0,
                "CPT → DUR direct", "≈ 2h 05m", 2480m, "ZAR", "Cheapflights.co.za"),
            new("dur-4", "CemAir", "5Z", "DUR", "King Shaka International", 0,
                "CPT → DUR direct", "≈ 2h 10m", 2690m, "ZAR", "Cheapflights.co.za"),
            new("dur-5", "South African Airways", "SA", "DUR", "King Shaka International", 1,
                "CPT → Johannesburg (JNB) → DUR", "≈ 4h 30m", 2980m, "ZAR", "Skyscanner.co.za")
        ],
        TopDestinations:
        [
            new(1, "Golden Mile & uShaka Marine World", "Durban", "Promenade, piers and Africa's largest aquarium.", "Families + beach days"),
            new(2, "Drakensberg (uKhahlamba)", "KwaZulu-Natal", "Amphitheatre escarpment, Tugela Falls and San rock art.", "Hiking"),
            new(3, "iSimangaliso Wetland Park", "St Lucia", "UNESCO site with hippos, crocodiles and turtle nesting beaches.", "Wildlife + wetlands"),
            new(4, "Hluhluwe–iMfolozi Park", "Zululand", "Oldest reserve in Africa and the best place to see white rhino.", "Big 5 safari"),
            new(5, "Valley of a Thousand Hills", "KwaZulu-Natal", "Ridge-top viewpoints and Zulu cultural villages inland of Durban.", "Scenic drive"),
            new(6, "Midlands Meander", "KwaZulu-Natal", "Craft studios, cheese farms and country pubs on the R103.", "Slow weekend"),
            new(7, "Anglo-Zulu Battlefields", "Northern KZN", "Isandlwana and Rorke's Drift with guided storytelling.", "History"),
            new(8, "Umhlanga Rocks", "North Coast", "Lighthouse promenade and the calmer, smarter beach strip.", "Relaxed base"),
            new(9, "Victoria Street Market", "Durban CBD", "Spice halls at the heart of Durban's Indian food culture.", "Food + shopping"),
            new(10, "Ballito & the Dolphin Coast", "North Coast", "Tidal pools, surf breaks and whale watching in season.", "Surf + coast")
        ],
        Packages:
        [
            new("dur-p1", "Durban Beachfront Getaway", "Travelstart", 3,
                "Golden Mile hotel, breakfast, uShaka entry", false, 3450m, "ZAR", "Travelstart"),
            new("dur-p2", "Drakensberg Mountain Escape", "SA-Venues", 3,
                "Central Berg resort, half board, guided hikes", false, 4200m, "ZAR", "SA-Venues"),
            new("dur-p3", "Zululand Safari & Beach", "Travelstart", 4,
                "Two nights St Lucia, two nights coastal, boat safari", false, 6890m, "ZAR", "Travelstart"),
            new("dur-p4", "Hluhluwe–iMfolozi Big 5 Safari", "Rhino Africa", 3,
                "Game lodge, open-vehicle drives, all meals", false, 7450m, "ZAR", "Rhino Africa"),
            new("dur-p5", "KZN Grand Tour", "Rhino Africa", 6,
                "Durban, Drakensberg, St Lucia and Battlefields with guide", false, 11900m, "ZAR", "Rhino Africa")
        ],
        Formula1: new F1Info(
            HostsRace: false,
            Headline: "No F1 race in Durban. South Africa's bid is for Kyalami near Johannesburg.",
            Events:
            [
                new(2026, "No South African Grand Prix", "—", "—", "", "", "Not scheduled",
                    "South Africa is not on the 2026 F1 calendar. The last race here was Kyalami in 1993."),
                new(2027, "South African Grand Prix (bid)", "Kyalami Grand Prix Circuit", "Midrand, Gauteng",
                    "", "", "Bid approved – not on calendar",
                    "Cabinet approved the bid in September 2025 and the FIA signed off Grade 1 upgrades, targeting 2027–2029. A calendar slot is still not awarded. Kyalami is ~600 km from Durban, roughly a 6-hour drive or a short JNB hop.")
            ])
    );
}
