import type {
  CurrencyOption,
  DestinationDetail,
  DestinationSummary,
  HealthInfo,
} from './types';

// Same-origin in production (the API serves the built SPA); Vite proxies /api in dev.
const BASE = '/api';

async function get<T>(path: string, signal?: AbortSignal): Promise<T> {
  const res = await fetch(`${BASE}${path}`, { signal });
  if (!res.ok) {
    throw new Error(`${res.status} ${res.statusText}`);
  }
  return (await res.json()) as T;
}

export const api = {
  health: (signal?: AbortSignal) => get<HealthInfo>('/health', signal),
  currencies: (signal?: AbortSignal) => get<CurrencyOption[]>('/currencies', signal),
  destinations: (signal?: AbortSignal) => get<DestinationSummary[]>('/destinations', signal),
  destination: (slug: string, currency: string, travellers: number, signal?: AbortSignal) =>
    get<DestinationDetail>(
      `/destinations/${slug}?currency=${encodeURIComponent(currency)}&travellers=${travellers}`,
      signal,
    ),
};
