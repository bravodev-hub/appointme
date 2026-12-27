import { formatDateRange } from './format-date-range';
import { expect, test } from 'vite-plus/test';

const format = (from: string, to: string, timeZone: string) =>
    // Intl puts thin spaces around the dash.
    formatDateRange(new Date(from), new Date(to), timeZone).replaceAll('\u2009', ' ');

test('should show a single day once', () => {
    expect(format('2026-03-05T00:00Z', '2026-03-06T00:00Z', 'UTC')).toBe('Mar 5, 2026');
});

test('should show the month once within a month', () => {
    expect(format('2026-03-05T00:00Z', '2026-03-09T00:00Z', 'UTC')).toBe('Mar 5 – 8, 2026');
});

test('should show both months across a month end', () => {
    expect(format('2026-03-30T00:00Z', '2026-04-06T00:00Z', 'UTC')).toBe('Mar 30 – Apr 5, 2026');
});

test('should show both years across a year end', () => {
    expect(format('2025-12-29T00:00Z', '2026-01-05T00:00Z', 'UTC')).toBe('Dec 29, 2025 – Jan 4, 2026');
});

test('should compare the months in the given time zone', () => {
    // March in Kiritimati (UTC+14) and in Pago Pago (UTC-11). On any computer, at least one of them touches two months.
    expect(format('2026-02-28T10:00Z', '2026-03-31T10:00Z', 'Pacific/Kiritimati')).toBe('Mar 1 – 31, 2026');
    expect(format('2026-03-01T11:00Z', '2026-04-01T11:00Z', 'Pacific/Pago_Pago')).toBe('Mar 1 – 31, 2026');
});
