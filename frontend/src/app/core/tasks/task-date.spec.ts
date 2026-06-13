import { dueDisplay, fromDateInputValue, toDateInputValue } from './task-date';

describe('task-date', () => {
  const today = '2026-06-12';

  describe('toDateInputValue', () => {
    it('takes the date portion of an ISO dueDate', () => {
      expect(toDateInputValue('2026-07-01T00:00:00+00:00')).toBe('2026-07-01');
    });

    it('returns an empty string for a null dueDate', () => {
      expect(toDateInputValue(null)).toBe('');
    });
  });

  describe('fromDateInputValue', () => {
    it('produces an ISO midnight-UTC date', () => {
      expect(fromDateInputValue('2026-08-15')).toBe('2026-08-15T00:00:00Z');
    });

    it('maps an empty field to null', () => {
      expect(fromDateInputValue('')).toBeNull();
    });
  });

  describe('dueDisplay', () => {
    it('reports no date with neutral urgency', () => {
      expect(dueDisplay(null, false, today)).toEqual({ label: 'No date', urgency: 'none' });
    });

    it('labels today and tomorrow and flags them as soon', () => {
      expect(dueDisplay('2026-06-12T00:00:00Z', false, today)).toEqual({ label: 'Today', urgency: 'soon' });
      expect(dueDisplay('2026-06-13T00:00:00Z', false, today)).toEqual({
        label: 'Tomorrow',
        urgency: 'soon',
      });
    });

    it('flags a past, not-done task as overdue', () => {
      expect(dueDisplay('2026-06-01T00:00:00Z', false, today).urgency).toBe('overdue');
    });

    it('never flags a done task as overdue or soon', () => {
      expect(dueDisplay('2026-06-01T00:00:00Z', true, today).urgency).toBe('normal');
      expect(dueDisplay('2026-06-12T00:00:00Z', true, today).urgency).toBe('normal');
    });

    it('labels yesterday and flags a not-done task as overdue', () => {
      expect(dueDisplay('2026-06-11T00:00:00Z', false, today)).toEqual({
        label: 'Yesterday',
        urgency: 'overdue',
      });
    });

    it('formats a far future date as a month and day', () => {
      expect(dueDisplay('2026-07-04T00:00:00Z', false, today)).toEqual({
        label: 'Jul 4',
        urgency: 'normal',
      });
    });

    it('appends the year when the due date is in a different year', () => {
      expect(dueDisplay('2027-03-04T00:00:00Z', false, today)).toEqual({
        label: 'Mar 4, 2027',
        urgency: 'normal',
      });
    });
  });
});
