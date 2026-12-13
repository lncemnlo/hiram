import { dueAt, dueDayRange, formatDateTime } from './dates';

describe('dates', () => {
  it('shows UTC times in Philippine time', () => {
    // 11 PM UTC is already 7 AM the next day in Manila.
    expect(formatDateTime('2026-12-14T23:05:00Z')).toMatch(/^Dec 15, 2026, 7:05\sAM$/);
  });

  it('makes a loan due at 5 PM in Manila', () => {
    expect(new Date(dueAt('2026-12-15')).toISOString()).toBe('2026-12-15T09:00:00.000Z');
  });

  it('offers today until 5 PM, then tomorrow', () => {
    expect(dueDayRange(new Date('2026-12-15T08:59:00Z')).min).toBe('2026-12-15');
    expect(dueDayRange(new Date('2026-12-15T09:00:00Z')).min).toBe('2026-12-16');
    // 4 AM in Manila, while it's still the 14th in UTC.
    expect(dueDayRange(new Date('2026-12-14T20:00:00Z')).min).toBe('2026-12-15');
  });

  it('never offers a due time more than 90 days away', () => {
    for (const now of ['2026-12-15T08:59:00Z', '2026-12-15T09:00:00Z', '2026-12-14T20:00:00Z']) {
      const days = (day: string) => (Date.parse(dueAt(day)) - Date.parse(now)) / 86_400_000;
      const { min, max } = dueDayRange(new Date(now));
      expect(days(min)).toBeGreaterThan(0);
      expect(days(max)).toBeLessThanOrEqual(90);
      expect(days(max)).toBeGreaterThan(89);
    }
  });
});
