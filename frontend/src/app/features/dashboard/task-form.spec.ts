import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';

import { TaskItem, TaskWrite } from '../../core/tasks/task-models';
import { TaskForm } from './task-form';

function task(overrides: Partial<TaskItem> = {}): TaskItem {
  return {
    id: '1',
    title: 'Existing task',
    description: 'Some details',
    status: 'InProgress',
    dueDate: '2026-07-01T00:00:00+00:00',
    createdAt: '2026-06-12T09:00:00+00:00',
    updatedAt: '2026-06-12T09:00:00+00:00',
    ...overrides,
  };
}

function render(taskInput: TaskItem | null) {
  const fixture = TestBed.createComponent(TaskForm);
  fixture.componentRef.setInput('task', taskInput);
  fixture.detectChanges();
  return fixture;
}

describe('TaskForm', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({ imports: [TaskForm] });
  });

  it('shows the create heading and CTA in create mode', () => {
    const fixture = render(null);
    const element = fixture.nativeElement as HTMLElement;
    expect(element.querySelector('h3')?.textContent).toContain('New task');
    expect(element.querySelector('button[type="submit"]')?.textContent).toContain('Create task');
  });

  it('prefills the form and shows the edit CTA in edit mode', () => {
    const fixture = render(task());
    const element = fixture.nativeElement as HTMLElement;

    expect(element.querySelector('h3')?.textContent).toContain('Edit task');
    expect(element.querySelector('button[type="submit"]')?.textContent).toContain('Save changes');
    expect(element.querySelector<HTMLInputElement>('#task-title')!.value).toBe('Existing task');
    expect(element.querySelector<HTMLSelectElement>('#task-status')!.value).toBe('InProgress');
    expect(element.querySelector<HTMLInputElement>('#task-due')!.value).toBe('2026-07-01');
  });

  it('blocks submit and shows a required error when the title is empty', () => {
    const fixture = render(null);
    let emitted = false;
    fixture.componentInstance.save.subscribe(() => (emitted = true));

    const form = (fixture.nativeElement as HTMLElement).querySelector('form')!;
    form.dispatchEvent(new Event('submit'));
    fixture.detectChanges();

    expect(emitted).toBe(false);
    expect((fixture.nativeElement as HTMLElement).querySelector('.tf-field-error')?.textContent).toContain(
      'title is required',
    );
  });

  it('emits a normalised write payload on valid submit (create)', () => {
    const fixture = render(null);
    let payload: TaskWrite | undefined;
    fixture.componentInstance.save.subscribe((p) => (payload = p));
    const element = fixture.nativeElement as HTMLElement;

    const title = element.querySelector<HTMLInputElement>('#task-title')!;
    title.value = '  New thing  ';
    title.dispatchEvent(new Event('input'));

    const status = element.querySelector<HTMLSelectElement>('#task-status')!;
    status.value = 'Done';
    status.dispatchEvent(new Event('change'));

    const due = element.querySelector<HTMLInputElement>('#task-due')!;
    due.value = '2026-08-15';
    due.dispatchEvent(new Event('input'));

    element.querySelector('form')!.dispatchEvent(new Event('submit'));

    expect(payload).toEqual({
      title: 'New thing',
      description: null,
      status: 'Done',
      dueDate: '2026-08-15T00:00:00Z',
    });
  });

  it('maps a server 400 errors dict onto the title field', () => {
    const fixture = render(null);
    const error = new HttpErrorResponse({
      status: 400,
      error: { errors: { title: ['Title already used.'] } },
    });

    fixture.componentInstance.applyServerError(error);
    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).querySelector('.tf-field-error')?.textContent).toContain(
      'Title already used.',
    );
  });

  it('emits cancel from the Cancel button', () => {
    const fixture = render(null);
    let cancelled = false;
    fixture.componentInstance.cancel.subscribe(() => (cancelled = true));

    Array.from((fixture.nativeElement as HTMLElement).querySelectorAll<HTMLButtonElement>('button'))
      .find((b) => b.textContent?.trim() === 'Cancel')!
      .click();

    expect(cancelled).toBe(true);
  });

  it('emits cancel when Escape is pressed', () => {
    const fixture = render(null);
    let cancelled = false;
    fixture.componentInstance.cancel.subscribe(() => (cancelled = true));

    (fixture.nativeElement as HTMLElement).dispatchEvent(
      new KeyboardEvent('keydown', { key: 'Escape', bubbles: true }),
    );

    expect(cancelled).toBe(true);
  });
});
