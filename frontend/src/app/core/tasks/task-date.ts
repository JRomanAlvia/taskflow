/**
 * Due-date helpers shared by the dashboard row (display) and the form (the
 * native date input). The contract carries dueDate as an ISO-8601 string with
 * offset (or null); the UI works with the calendar date only.
 */

const MONTHS = [
  'Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun',
  'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec',
];

/** Whole-day difference between two `yyyy-mm-dd` dates, b - a. */
function dayDiff(aIso: string, bIso: string): number {
  const a = Date.parse(`${aIso}T00:00:00Z`);
  const b = Date.parse(`${bIso}T00:00:00Z`);
  return Math.round((b - a) / 86_400_000);
}

/** Local `yyyy-mm-dd` for the given date (default: today). */
export function isoDate(date: Date = new Date()): string {
  const year = date.getFullYear();
  const month = `${date.getMonth() + 1}`.padStart(2, '0');
  const day = `${date.getDate()}`.padStart(2, '0');
  return `${year}-${month}-${day}`;
}

/** The `yyyy-mm-dd` value a native date input expects, from a contract dueDate. */
export function toDateInputValue(dueDate: string | null): string {
  return dueDate ? dueDate.slice(0, 10) : '';
}

/**
 * Turns a date-input value into the contract payload: an ISO date at midnight
 * UTC, or null when the field is left blank. (PUT/POST accept a nullable
 * dueDate.)
 */
export function fromDateInputValue(value: string): string | null {
  return value ? `${value}T00:00:00Z` : null;
}

export type DueUrgency = 'overdue' | 'soon' | 'normal' | 'none';

export interface DueDisplay {
  label: string;
  urgency: DueUrgency;
}

/**
 * Human label + urgency for the row's due date, colour-coded per the design:
 * overdue (danger) and due today/tomorrow (primary) only for tasks that are
 * not Done; everything else is neutral.
 */
export function dueDisplay(dueDate: string | null, isDone: boolean, today: string = isoDate()): DueDisplay {
  if (!dueDate) {
    return { label: 'No date', urgency: 'none' };
  }
  const date = dueDate.slice(0, 10);
  const diff = dayDiff(today, date);
  const parsed = new Date(`${date}T00:00:00`);
  let label = `${MONTHS[parsed.getMonth()]} ${parsed.getDate()}`;
  const todayYear = new Date(`${today}T00:00:00`).getFullYear();
  if (parsed.getFullYear() !== todayYear) {
    label += `, ${parsed.getFullYear()}`;
  }
  if (diff === 0) label = 'Today';
  else if (diff === 1) label = 'Tomorrow';
  else if (diff === -1) label = 'Yesterday';

  let urgency: DueUrgency = 'normal';
  if (!isDone && diff < 0) urgency = 'overdue';
  else if (!isDone && diff >= 0 && diff <= 1) urgency = 'soon';
  return { label, urgency };
}
