import { formatTimeZoneLabel, listTimeZones } from './timezone';
import { expect, test } from 'vite-plus/test';

// These time zones have no daylight saving time, so their offset doesn't depend on the day of the test run.
test.each([
    ['UTC', '(GMT+00:00) UTC'],
    ['Asia/Tokyo', '(GMT+09:00) Asia/Tokyo'],
    ['Asia/Kolkata', '(GMT+05:30) Asia/Kolkata'],
    ['Asia/Kathmandu', '(GMT+05:45) Asia/Kathmandu'],
    ['Pacific/Marquesas', '(GMT-09:30) Pacific/Marquesas'],
])('should show the offset of %s', (timeZone, label) => {
    expect(formatTimeZoneLabel(timeZone)).toBe(label);
});

test('should list time zones from west to east, then by name', () => {
    const timeZones = listTimeZones();
    const inOrder = ['Pacific/Marquesas', 'Asia/Karachi', 'Asia/Tashkent', 'Asia/Colombo', 'Asia/Dhaka', 'Asia/Tokyo'];

    expect(timeZones.filter(timeZone => inOrder.includes(timeZone))).toEqual(inOrder);
});
