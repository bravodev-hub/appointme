import { Temporal } from 'temporal-polyfill';

/** Shows a time zone with its current offset: "(GMT+05:30) Asia/Kolkata". */
export const formatTimeZoneLabel = (timeZone: string): string =>
    `(GMT${Temporal.Now.zonedDateTimeISO(timeZone).offset}) ${timeZone}`;

/** The time zones that the browser knows, from west to east, then by name. */
export const listTimeZones = (): string[] =>
    Intl.supportedValuesOf('timeZone')
        .map(id => ({ id, offset: Temporal.Now.zonedDateTimeISO(id).offsetNanoseconds }))
        .sort((left, right) => left.offset - right.offset || left.id.localeCompare(right.id))
        .map(({ id }) => id);
