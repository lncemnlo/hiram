/** Times are stored in UTC and shown in Philippine time: UTC+8 all year (FR-09). */
const HOUR = 60 * 60 * 1000;
const DAY = 24 * HOUR;

/** Items are due at 5:00 PM, the end of the school or office day. */
const DUE_HOUR = 17;
const DUE_OFFSET = (DUE_HOUR - 8) * HOUR;

/** FR-05: a loan can be at most 90 days long. */
const MAX_LOAN_DAYS = 90;

const dateTime = new Intl.DateTimeFormat('en-US', {
  timeZone: 'Asia/Manila',
  month: 'short',
  day: 'numeric',
  year: 'numeric',
  hour: 'numeric',
  minute: '2-digit',
});

export function formatDateTime(iso: string): string {
  return dateTime.format(new Date(iso));
}

/** The moment a loan is due, from the day picked in the form ("2026-12-15"). */
export function dueAt(day: string): string {
  return `${day}T${DUE_HOUR}:00:00+08:00`;
}

const isoDay = (time: number) => new Date(time).toISOString().slice(0, 10);

/** The first and last day the form may offer. Today is out once it's past 5:00 PM. */
export function dueDayRange(now: Date): { min: string; max: string } {
  const sinceDueTime = now.getTime() - DUE_OFFSET;
  return { min: isoDay(sinceDueTime + DAY), max: isoDay(sinceDueTime + MAX_LOAN_DAYS * DAY) };
}
