import { parseInputDateTime, toDateInputValue, toTimeInputValue } from './input-formatters';
import { expect, test } from 'vite-plus/test';

test('should show a time as the wall clock of the time zone', () => {
    expect(toDateInputValue('2026-07-01T23:30:00Z', 'Europe/London')).toBe('2026-07-02');
    expect(toTimeInputValue('2026-07-01T23:30:00Z', 'Europe/London')).toBe('00:30');
});

test('should read an input as the wall clock of the time zone', () => {
    expect(parseInputDateTime('2026-07-01', '09:00', 'Europe/London')).toBe('2026-07-01T08:00:00Z');
    expect(parseInputDateTime('2026-12-01', '09:00', 'Europe/London')).toBe('2026-12-01T09:00:00Z');
});

test('should move a time that the clocks skip to an hour later', () => {
    // On 2026-03-29 London goes from 01:00 straight to 02:00.
    const start = parseInputDateTime('2026-03-29', '01:30', 'Europe/London');

    expect(toTimeInputValue(start, 'Europe/London')).toBe('02:30');
});

test('should take the first of two times when the clocks go back', () => {
    // On 2026-10-25 London has 01:30 twice, first in summer time.
    expect(parseInputDateTime('2026-10-25', '01:30', 'Europe/London')).toBe('2026-10-25T00:30:00Z');
});
