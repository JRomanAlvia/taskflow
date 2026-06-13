import { TestBed } from '@angular/core/testing';

import { TaskItem } from '../../core/tasks/task-models';
import { TaskRow } from './task-row';

function task(overrides: Partial<TaskItem> = {}): TaskItem {
  return {
    id: '1',
    title: 'Write the report',
    description: null,
    status: 'Pending',
    dueDate: null,
    createdAt: '2026-06-12T09:00:00+00:00',
    updatedAt: '2026-06-12T09:00:00+00:00',
    ...overrides,
  };
}

function render(input: TaskItem) {
  const fixture = TestBed.createComponent(TaskRow);
  fixture.componentRef.setInput('task', input);
  fixture.detectChanges();
  return fixture;
}

describe('TaskRow', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({ imports: [TaskRow] });
  });

  it('shows the task title', () => {
    const fixture = render(task({ title: 'Ship it' }));
    expect((fixture.nativeElement as HTMLElement).querySelector('.task-title')?.textContent).toContain(
      'Ship it',
    );
  });

  it('colour-codes the status pill via the status key class', () => {
    const pending = render(task({ status: 'Pending' }));
    expect(
      (pending.nativeElement as HTMLElement).querySelector('.status-select')?.classList,
    ).toContain('tf-status--pending');

    const inProgress = render(task({ status: 'InProgress' }));
    expect(
      (inProgress.nativeElement as HTMLElement).querySelector('.status-select')?.classList,
    ).toContain('tf-status--in-progress');

    const done = render(task({ status: 'Done' }));
    expect((done.nativeElement as HTMLElement).querySelector('.status-select')?.classList).toContain(
      'tf-status--done',
    );
  });

  it('shows the In Progress label (not the raw InProgress string)', () => {
    const fixture = render(task({ status: 'InProgress' }));
    const options = (fixture.nativeElement as HTMLElement).querySelectorAll('option');
    const labels = Array.from(options).map((o) => o.textContent?.trim());
    expect(labels).toContain('In Progress');
    expect(labels).not.toContain('InProgress');
  });

  it('marks an overdue, not-done task with the overdue due class', () => {
    const fixture = render(task({ status: 'Pending', dueDate: '2000-01-01T00:00:00+00:00' }));
    expect((fixture.nativeElement as HTMLElement).querySelector('.task-due')?.classList).toContain(
      'task-due--overdue',
    );
  });

  it('shows "No date" when there is no due date', () => {
    const fixture = render(task({ dueDate: null }));
    expect((fixture.nativeElement as HTMLElement).querySelector('.task-due')?.textContent).toContain(
      'No date',
    );
  });

  it('emits statusChange with the contract status when the select changes', () => {
    const fixture = render(task({ status: 'Pending' }));
    let emitted: string | undefined;
    fixture.componentInstance.statusChange.subscribe((s) => (emitted = s));

    const select = (fixture.nativeElement as HTMLElement).querySelector<HTMLSelectElement>(
      '.status-select',
    )!;
    select.value = 'Done';
    select.dispatchEvent(new Event('change'));

    expect(emitted).toBe('Done');
  });

  it('emits edit and remove from the action buttons', () => {
    const fixture = render(task());
    let edited = false;
    let removed = false;
    fixture.componentInstance.edit.subscribe(() => (edited = true));
    fixture.componentInstance.remove.subscribe(() => (removed = true));

    const element = fixture.nativeElement as HTMLElement;
    element.querySelector<HTMLButtonElement>('[aria-label="Edit task"]')!.click();
    element.querySelector<HTMLButtonElement>('[aria-label="Delete task"]')!.click();

    expect(edited).toBe(true);
    expect(removed).toBe(true);
  });
});
