# Davand & Chad Travels — Budget Planner

Travel budget planner for trips out of **Cape Town International (CPT)**, covering
**Portugal**, **Japan** and **Durban**. React front end, .NET 10 back end.

## Run it

```powershell
.\start.ps1
```

Then open **http://localhost:5080** on this machine, or **http://<your-lan-ip>:5080**
on your phone (same Wi-Fi). The script prints both.

First time only, in an **admin** PowerShell, so Windows lets your phone through:

```powershell
New-NetFirewallRule -DisplayName 'DavandChadTravels 5080' -Direction Inbound `
  -LocalPort 5080 -Protocol TCP -Action Allow -Profile Private
```

### Developing

```powershell
cd backend\DavandChad.Api; dotnet run     # API on :5080
cd frontend; npm run dev                  # Vite on :5173, proxies /api
```

## What's live and what isn't

| Data | Live? | Source |
|---|---|---|
| Currency conversion | **Yes** | [frankfurter.dev](https://frankfurter.dev) (ECB), 10-min cache, `open.er-api.com` fallback, pinned table as last resort |
| Flight fares | Baseline | Researched 2026-08-15 from Skyscanner / momondo / Cheapflights. **Becomes live** with Amadeus credentials — see below |
| Tour packages | Baseline | Researched operator pricing (TourRadar, G Adventures, Intrepid, Travelstart, Rhino Africa) |
| F1 dates | Static | Official F1 / circuit announcements, Aug 2026 |

Every price is stored in its **source currency** and converted through a live ZAR rate on
each request, so switching currency re-prices the whole page against the real market rate.

### Turning on live flight fares

Get free test credentials at [developers.amadeus.com](https://developers.amadeus.com), then:

```powershell
$env:AMADEUS_CLIENT_ID     = 'your-key'
$env:AMADEUS_CLIENT_SECRET = 'your-secret'
.\start.ps1
```

`Program.cs` swaps `CuratedFlightOfferProvider` for `AmadeusFlightOfferProvider`
automatically. Any API failure falls back to the baseline so the UI never breaks.
Point `AMADEUS_BASE_URL` at `https://api.amadeus.com` for production inventory.

## API

| Endpoint | Purpose |
|---|---|
| `GET /api/health` | Status + which flight provider is active |
| `GET /api/currencies` | The 10 supported currencies |
| `GET /api/fx` | Current ZAR-based rate snapshot |
| `GET /api/destinations` | Tab list |
| `GET /api/destinations/{slug}?currency=ZAR&travellers=2` | Everything for one tab |

`slug` is `portugal`, `japan` or `durban`. `travellers` is clamped to 1–20.

## F1 2026 / 2027 at a glance

- **Portugal** — no 2026 race. Portimão is **confirmed for 2027 and 2028** (replacing the
  Dutch GP); the exact weekend hasn't been published yet.
- **Japan** — Suzuka, **27–29 March 2026** (already run). 2027 provisionally **26–28 March**,
  calendar not yet official.
- **Durban** — no race. South Africa's bid is for **Kyalami** near Johannesburg (~600 km away),
  approved by Cabinet for a 2027–2029 slot but **not yet awarded** a calendar date.

## Layout

```
backend/DavandChad.Api/
  Program.cs                     endpoints + DI
  Data/TravelCatalog.cs          all researched flight/tour/F1 data
  Services/FxRateService.cs      live rates + conversion
  Services/FlightOfferProviders.cs   curated + Amadeus providers
  Models/Contracts.cs
  wwwroot/                       built React app (generated)
frontend/src/
  App.tsx  api.ts  format.ts  types.ts  index.css
```

Prices are indicative planning figures — confirm with the airline or operator before booking.
