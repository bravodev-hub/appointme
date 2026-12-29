import { LOCALE } from './locale';

/**
 * Render a date range as a single locale-aware string. The end is treated as
 * exclusive (end − 1 ms inclusive) so a half-open range like
 * [Mar 5 00:00, Mar 9 00:00) prints as "Mar 5 – 8, 2026".
 */
export const formatDateRange = (start: Date, end: Date, timeZone: string): string =>
    new Intl.DateTimeFormat(LOCALE, { month: 'short', day: 'numeric', year: 'numeric', timeZone }).formatRange(
        start,
        new Date(end.getTime() - 1),
    );
