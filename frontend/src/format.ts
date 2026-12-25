import type { Money } from './types';

const LOCALES: Record<string, string> = {
  ZAR: 'en-ZA',
  EUR: 'de-DE',
  GBP: 'en-GB',
  JPY: 'ja-JP',
  CHF: 'de-CH',
};

/** Travel budgets don't need cents — only show them for genuinely small amounts. */
export function formatMoney(money: Money | undefined, opts: { compact?: boolean } = {}): string {
  if (!money) return '—';
  const { currency, amount } = money;
  const locale = LOCALES[currency] ?? 'en-US';
  const showCents = currency !== 'JPY' && Math.abs(amount) < 100;

  return new Intl.NumberFormat(locale, {
    style: 'currency',
    currency,
    currencyDisplay: 'narrowSymbol',
    minimumFractionDigits: showCents ? 2 : 0,
    maximumFractionDigits: showCents ? 2 : 0,
    notation: opts.compact ? 'compact' : 'standard',
  }).format(amount);
}

const MONTHS = [
  'January', 'February', 'March', 'April', 'May', 'June',
  'July', 'August', 'September', 'October', 'November', 'December',
];

/** "2027-03-26" + "2027-03-28" → "26 – 28 March 2027". */
export function formatDateRange(start: string, end: string): string {
  if (!start) return 'Date to be announced';

  const [sy, sm, sd] = start.split('-').map(Number);
  if (!end || end === start) return `${sd} ${MONTHS[sm - 1]} ${sy}`;

  const [ey, em, ed] = end.split('-').map(Number);
  if (sy === ey && sm === em) return `${sd} – ${ed} ${MONTHS[sm - 1]} ${sy}`;
  if (sy === ey) return `${sd} ${MONTHS[sm - 1]} – ${ed} ${MONTHS[em - 1]} ${sy}`;
  return `${sd} ${MONTHS[sm - 1]} ${sy} – ${ed} ${MONTHS[em - 1]} ${ey}`;
}

export function statusClass(status: string): string {
  const s = status.toLowerCase();
  if (s.includes('confirmed')) return 'confirmed';
  if (s.includes('provisional') || s.includes('bid')) return 'provisional';
  return 'none';
}

export function relativeTime(iso: string): string {
  const seconds = Math.max(0, Math.round((Date.now() - new Date(iso).getTime()) / 1000));
  if (seconds < 45) return 'just now';
  if (seconds < 90) return '1 min ago';
  if (seconds < 3600) return `${Math.round(seconds / 60)} min ago`;
  return `${Math.round(seconds / 3600)} h ago`;
}
