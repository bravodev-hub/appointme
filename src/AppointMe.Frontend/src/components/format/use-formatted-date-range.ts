import { formatDateRange } from './format-date-range';
import { toDate } from './to-date';
import { useTimeZone } from './use-time-zone';
import { useCallback } from 'react';

interface FormatDateRangeFn {
    (from: Date | string | number, to: Date | string | number): string;
    (from: undefined | null, to: Date | string | number | undefined | null): undefined;
    (from: Date | string | number | undefined | null, to: undefined | null): undefined;
    (
        from: Date | string | number | undefined | null,
        to: Date | string | number | undefined | null,
    ): string | undefined;
}

/**
 * Returns a memoised, timezone-aware date-range formatter bound to the current
 * company's IANA timezone.
 *
 * @example
 *   const formatDateRange = useFormattedDateRange();
 *   formatDateRange(range.from, range.to)   // "Mar 5 – 8, 2026"
 */
export const useFormattedDateRange = (): FormatDateRangeFn => {
    const timeZone = useTimeZone();

    return useCallback(
        (
            from: Date | string | number | undefined | null,
            to: Date | string | number | undefined | null,
        ): string | undefined => {
            if (from == null || to == null) {
                return undefined;
            }
            return formatDateRange(toDate(from), toDate(to), timeZone);
        },
        [timeZone],
    ) as FormatDateRangeFn;
};
