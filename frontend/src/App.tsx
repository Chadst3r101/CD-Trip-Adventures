import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { api } from './api';
import { formatDateRange, formatMoney, relativeTime, statusClass } from './format';
import type {
  CurrencyOption,
  DestinationDetail,
  DestinationSummary,
  HealthInfo,
} from './types';

const FLAGS: Record<string, string> = { portugal: '🇵🇹', japan: '🇯🇵', durban: '🇿🇦' };
const REFRESH_MS = 60_000;
const MAX_TRAVELLERS = 20;

export default function App() {
  const [destinations, setDestinations] = useState<DestinationSummary[]>([]);
  const [currencies, setCurrencies] = useState<CurrencyOption[]>([]);
  const [health, setHealth] = useState<HealthInfo | null>(null);

  const [slug, setSlug] = useState<string>('portugal');
  const [currency, setCurrency] = useState<string>('ZAR');
  const [travellers, setTravellers] = useState<number>(1);

  const [detail, setDetail] = useState<DestinationDetail | null>(null);
  const [loading, setLoading] = useState(true);
  const [refreshing, setRefreshing] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [tick, setTick] = useState(0);

  // Keeps the previous numbers on screen (dimmed) while new ones load.
  const hasLoadedOnce = useRef(false);

  useEffect(() => {
    const ac = new AbortController();
    Promise.all([
      api.destinations(ac.signal),
      api.currencies(ac.signal),
      api.health(ac.signal),
    ])
      .then(([d, c, h]) => {
        setDestinations(d);
        setCurrencies(c);
        setHealth(h);
        if (d.length && !d.some((x) => x.slug === slug)) setSlug(d[0].slug);
      })
      .catch((e) => {
        if (e.name !== 'AbortError') setError(e.message);
      });
    return () => ac.abort();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  useEffect(() => {
    const ac = new AbortController();
    if (hasLoadedOnce.current) setRefreshing(true);
    else setLoading(true);

    api
      .destination(slug, currency, travellers, ac.signal)
      .then((d) => {
        setDetail(d);
        setError(null);
        hasLoadedOnce.current = true;
      })
      .catch((e) => {
        if (e.name !== 'AbortError') setError(e.message);
      })
      .finally(() => {
        if (!ac.signal.aborted) {
          setLoading(false);
          setRefreshing(false);
        }
      });

    return () => ac.abort();
  }, [slug, currency, travellers, tick]);

  // Live pulse: re-price against the latest FX every minute.
  useEffect(() => {
    const id = setInterval(() => setTick((t) => t + 1), REFRESH_MS);
    return () => clearInterval(id);
  }, []);

  const adjustTravellers = useCallback((delta: number) => {
    setTravellers((t) => Math.min(MAX_TRAVELLERS, Math.max(1, t + delta)));
  }, []);

  const tabs = useMemo(
    () => (destinations.length ? destinations : []),
    [destinations],
  );

  return (
    <div className="shell">
      <header className="masthead">
        <div className="brand">
          <div className="brand-mark">✈</div>
          <div>
            <h1>Davand &amp; Chad Travels</h1>
            <p>Budget planner · from Cape Town (CPT)</p>
          </div>
        </div>

        <div className="controls">
          <div className="field">
            <label htmlFor="travellers">Travellers</label>
            <div className="stepper">
              <button
                type="button"
                onClick={() => adjustTravellers(-1)}
                disabled={travellers <= 1}
                aria-label="Remove a traveller"
              >
                −
              </button>
              <input
                id="travellers"
                type="number"
                inputMode="numeric"
                min={1}
                max={MAX_TRAVELLERS}
                value={travellers}
                onChange={(e) => {
                  const v = Number(e.target.value);
                  if (Number.isFinite(v)) setTravellers(Math.min(MAX_TRAVELLERS, Math.max(1, Math.floor(v))));
                }}
              />
              <button
                type="button"
                onClick={() => adjustTravellers(1)}
                disabled={travellers >= MAX_TRAVELLERS}
                aria-label="Add a traveller"
              >
                +
              </button>
            </div>
          </div>

          <div className="field">
            <label htmlFor="currency">Currency</label>
            <select
              id="currency"
              className="chrome-select"
              value={currency}
              onChange={(e) => setCurrency(e.target.value)}
            >
              {currencies.map((c) => (
                <option key={c.code} value={c.code}>
                  {c.code} — {c.name}
                </option>
              ))}
            </select>
          </div>

          {detail && (
            <div className="fx-chip" title={`Rates from ${detail.fx.provider}`}>
              <span className={`pulse${detail.fx.isLive ? '' : ' stale'}`} />
              <span>
                {detail.fx.isLive ? 'Live rates' : 'Offline rates'} · {detail.fx.ratesDate} ·{' '}
                {relativeTime(detail.fx.fetchedAtUtc)}
              </span>
            </div>
          )}
        </div>

        <div className="tabs" role="tablist" aria-label="Destinations">
          {tabs.map((d) => (
            <button
              key={d.slug}
              role="tab"
              className="tab"
              aria-selected={d.slug === slug}
              onClick={() => setSlug(d.slug)}
            >
              {FLAGS[d.slug] ?? '•'} {d.name}
              <small>{d.country}</small>
            </button>
          ))}
        </div>
      </header>

      {loading && !detail && (
        <div className="state">
          <div className="spinner" />
          Pricing your trip…
        </div>
      )}

      {error && !detail && (
        <div className="state">
          <p>Couldn't reach the pricing API — {error}</p>
          <button className="retry" onClick={() => setTick((t) => t + 1)}>
            Try again
          </button>
        </div>
      )}

      {detail && (
        <main className={refreshing ? 'fading' : undefined}>
          <Hero detail={detail} />
          <Flights detail={detail} />
          <Packages detail={detail} />
          <TopDestinations detail={detail} />
          <Formula1 detail={detail} />
          <Footnotes detail={detail} health={health} />
        </main>
      )}
    </div>
  );
}

function Hero({ detail }: { detail: DestinationDetail }) {
  const people = detail.travellers;
  const label = people === 1 ? 'per person' : `for ${people} people`;

  return (
    <section
      className="hero"
      style={{ ['--hero-accent' as string]: detail.heroAccent } as React.CSSProperties}
    >
      <div className="country">
        {detail.country} · from {detail.originAirport}
      </div>
      <h2>
        {FLAGS[detail.slug] ?? ''} {detail.name}
      </h2>
      <p className="tagline">{detail.tagline}</p>

      <dl className="hero-figures">
        <div className="figure">
          <dt>Cheapest flight</dt>
          <dd className="num">{formatMoney(detail.budget.cheapestFlightPerPerson)}</dd>
          <div className="sub">per person, return</div>
        </div>
        <div className="figure">
          <dt>Flights {label}</dt>
          <dd className="num">{formatMoney(detail.budget.cheapestFlightTotal)}</dd>
          <div className="sub">
            {people} × {formatMoney(detail.budget.cheapestFlightPerPerson)}
          </div>
        </div>
        <div className="figure">
          <dt>Cheapest package</dt>
          <dd className="num">{formatMoney(detail.budget.cheapestPackageTotal)}</dd>
          <div className="sub">{label}</div>
        </div>
        <div className="figure total">
          <dt>Estimated trip total</dt>
          <dd className="num">{formatMoney(detail.budget.estimatedTripTotal)}</dd>
          <div className="sub">flights + package</div>
        </div>
      </dl>
    </section>
  );
}

function Flights({ detail }: { detail: DestinationDetail }) {
  const many = detail.travellers > 1;

  return (
    <section className="section">
      <SectionHead
        title="Top 5 cheapest flights"
        hint={`Return economy · ${detail.originAirport} → ${detail.flights[0]?.destinationCode ?? ''}`}
      />
      <div className="card">
        {detail.flights.map((f, i) => (
          <div key={f.id} className={`row${i === 0 ? ' best' : ''}`}>
            <div className="rank num">{i + 1}</div>
            <div>
              <div className="row-title">
                {f.airline}{' '}
                {f.stops === 0 ? (
                  <span className="badge direct">Direct</span>
                ) : (
                  <span className="badge">
                    {f.stops} stop{f.stops > 1 ? 's' : ''}
                  </span>
                )}
                {i === 0 && <span className="badge cheapest"> Cheapest</span>}
              </div>
              <div className="row-meta">
                {f.route}
                <span className="dot">·</span>
                {f.durationLabel}
                <span className="dot">·</span>
                {f.destinationAirport}
              </div>
            </div>
            <div className="price">
              <div className="main">{formatMoney(many ? f.priceTotal : f.pricePerPerson)}</div>
              <div className="sub">
                {many ? `${detail.travellers} pax · ${formatMoney(f.pricePerPerson)} ea` : 'per person'}
              </div>
            </div>
          </div>
        ))}
      </div>
    </section>
  );
}

function Packages({ detail }: { detail: DestinationDetail }) {
  const many = detail.travellers > 1;

  return (
    <section className="section">
      <SectionHead title="Top 5 cheapest tour packages" hint="Land-only unless noted" />
      <div className="card">
        {detail.packages.map((p, i) => (
          <div key={p.id} className={`row${i === 0 ? ' best' : ''}`}>
            <div className="rank num">{i + 1}</div>
            <div>
              <div className="row-title">
                {p.name}{' '}
                <span className="badge">{p.nights} nights</span>
                {p.flightsIncluded && <span className="badge direct"> Flights incl.</span>}
              </div>
              <div className="row-meta">
                {p.operator}
                <span className="dot">·</span>
                {p.highlights}
              </div>
            </div>
            <div className="price">
              <div className="main">{formatMoney(many ? p.priceTotal : p.pricePerPerson)}</div>
              <div className="sub">
                {many ? `${detail.travellers} pax · ${formatMoney(p.pricePerPerson)} ea` : 'per person'}
              </div>
            </div>
          </div>
        ))}
      </div>
    </section>
  );
}

function TopDestinations({ detail }: { detail: DestinationDetail }) {
  return (
    <section className="section">
      <SectionHead
        title={`Top 10 places to see in ${detail.name}`}
        hint="Ranked for first-time visitors"
      />
      <div className="dest-grid">
        {detail.topDestinations.map((d) => (
          <article key={d.rank} className="dest">
            <div className="dest-top">
              <span className="dest-rank num">{String(d.rank).padStart(2, '0')}</span>
              <div>
                <h4>{d.name}</h4>
                <div className="region">{d.region}</div>
              </div>
            </div>
            <p>{d.summary}</p>
            <span className="badge">{d.bestFor}</span>
          </article>
        ))}
      </div>
    </section>
  );
}

function Formula1({ detail }: { detail: DestinationDetail }) {
  const f1 = detail.formula1;

  return (
    <section className="section">
      <SectionHead title="Formula 1 — 2026 &amp; 2027" hint="Plan the trip around a race weekend" />
      <div className="card">
        <div className="f1-headline">
          <span className="f1-flag">{f1.hostsRace ? '🏁' : '🚫'}</span>
          <span>{f1.headline}</span>
        </div>
        {f1.events.map((e, i) => (
          <div key={`${e.season}-${i}`} className="f1-row">
            <div className="f1-top">
              <span className="f1-season">{e.season}</span>
              <span className="f1-name">{e.grandPrix}</span>
              <span className={`status ${statusClass(e.status)}`}>{e.status}</span>
            </div>
            {e.circuit !== '—' && (
              <div className="f1-dates num">
                {formatDateRange(e.startDate, e.endDate)} · {e.circuit}, {e.locality}
              </div>
            )}
            <div className="f1-note">{e.note}</div>
          </div>
        ))}
      </div>
    </section>
  );
}

function Footnotes({ detail, health }: { detail: DestinationDetail; health: HealthInfo | null }) {
  return (
    <div className="note">
      <p>
        <strong>Currency:</strong> converted live from source currency via{' '}
        {detail.fx.provider} (base ZAR, rates dated {detail.fx.ratesDate}). Default currency is ZAR;
        the switcher re-prices every figure on this page.
      </p>
      <p>
        <strong>Flight prices:</strong>{' '}
        {health?.flightPricesAreLive
          ? 'live fares from the Amadeus API, refreshed every 30 minutes.'
          : `researched baseline fares captured on ${detail.flights[0]?.pricedOn ?? '2026-08-15'} from public aggregators (${[
              ...new Set(detail.flights.map((f) => f.priceSource)),
            ].join(', ')}). Only the currency conversion is live — set AMADEUS_CLIENT_ID and AMADEUS_CLIENT_SECRET to switch to real-time fares.`}
      </p>
      <p>
        <strong>Package prices:</strong> indicative per-person operator pricing, land-only unless
        marked. Always confirm on the operator's site before booking.
      </p>
    </div>
  );
}

function SectionHead({ title, hint }: { title: string; hint?: string }) {
  return (
    <div className="section-head">
      <h3>{title}</h3>
      <div className="rule" />
      {hint && <span className="hint">{hint}</span>}
    </div>
  );
}
