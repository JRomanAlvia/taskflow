import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { vi } from 'vitest';

import { AuthStore } from '../../core/auth/auth-store';
import { UserProfile } from '../../core/auth/auth-models';
import { TaskItem } from '../../core/tasks/task-models';
import { TasksStore } from '../../core/tasks/tasks-store';
import { DashboardPage } from './dashboard-page';

function task(id: string, overrides: Partial<TaskItem> = {}): TaskItem {
  return {
    id,
    title: `Task ${id}`,
    description: null,
    status: 'Pending',
    dueDate: null,
    createdAt: '2026-06-12T09:00:00+00:00',
    updatedAt: '2026-06-12T09:00:00+00:00',
    ...overrides,
  };
}

describe('DashboardPage', () => {
  const currentUser = signal<UserProfile | null>(null);
  const tasks = signal<TaskItem[]>([]);
  const loading = signal(false);
  const error = signal<string | null>(null);

  let auth: {
    currentUser: typeof currentUser;
    loadCurrentUser: ReturnType<typeof vi.fn>;
    logout: ReturnType<typeof vi.fn>;
  };
  let store: {
    tasks: typeof tasks;
    loading: typeof loading;
    error: typeof error;
    isEmpty: () => boolean;
    load: ReturnType<typeof vi.fn>;
    create: ReturnType<typeof vi.fn>;
    update: ReturnType<typeof vi.fn>;
    remove: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {
    currentUser.set(null);
    tasks.set([]);
    loading.set(false);
    error.set(null);

    auth = {
      currentUser,
      loadCurrentUser: vi.fn(() => Promise.resolve()),
      logout: vi.fn(),
    };
    store = {
      tasks,
      loading,
      error,
      isEmpty: () => tasks().length === 0,
      load: vi.fn(() => Promise.resolve()),
      create: vi.fn(() => Promise.resolve()),
      update: vi.fn(() => Promise.resolve()),
      remove: vi.fn(() => Promise.resolve()),
    };

    TestBed.configureTestingModule({
      imports: [DashboardPage],
      providers: [
        { provide: AuthStore, useValue: auth },
        { provide: TasksStore, useValue: store },
      ],
    });
    await TestBed.compileComponents();
  });

  function render() {
    const fixture = TestBed.createComponent(DashboardPage);
    fixture.detectChanges();
    return fixture;
  }

  it('loads tasks and the profile on creation', () => {
    render();

    expect(store.load).toHaveBeenCalledTimes(1);
    expect(auth.loadCurrentUser).toHaveBeenCalledTimes(1);
  });

  it('shows the loading skeletons while loading', () => {
    loading.set(true);
    const fixture = render();

    const element = fixture.nativeElement as HTMLElement;
    expect(element.querySelectorAll('.skeleton-row').length).toBeGreaterThan(0);
    expect(element.querySelector('app-task-row')).toBeNull();
  });

  it('shows the empty state with a create CTA when there are no tasks', () => {
    const fixture = render();

    const element = fixture.nativeElement as HTMLElement;
    expect(element.querySelector('.empty-title')?.textContent).toContain('No tasks yet');
    expect(element.querySelector('.empty-cta')).not.toBeNull();
    expect(element.querySelector('app-task-row')).toBeNull();
  });

  it('renders a row per task', () => {
    tasks.set([task('1'), task('2', { status: 'Done' })]);
    const fixture = render();

    const rows = (fixture.nativeElement as HTMLElement).querySelectorAll('app-task-row');
    expect(rows.length).toBe(2);
  });

  it('surfaces a load error banner with a retry', () => {
    error.set('Boom');
    const fixture = render();

    const element = fixture.nativeElement as HTMLElement;
    expect(element.querySelector('.list-banner')?.textContent).toContain('Boom');

    element.querySelector<HTMLButtonElement>('.retry')!.click();
    // load is called once on init, again on retry.
    expect(store.load).toHaveBeenCalledTimes(2);
  });

  it('filters the list by status chip', () => {
    tasks.set([task('1', { status: 'Pending' }), task('2', { status: 'Done' })]);
    const fixture = render();
    const element = fixture.nativeElement as HTMLElement;

    const doneChip = Array.from(element.querySelectorAll<HTMLButtonElement>('.chip')).find((c) =>
      c.textContent?.includes('Done'),
    )!;
    doneChip.click();
    fixture.detectChanges();

    expect(element.querySelectorAll('app-task-row').length).toBe(1);
  });

  it('opens the create dialog from the New task button', () => {
    const fixture = render();
    const element = fixture.nativeElement as HTMLElement;

    expect(element.querySelector('app-task-form')).toBeNull();
    element.querySelector<HTMLButtonElement>('.new-task-btn')!.click();
    fixture.detectChanges();

    expect(element.querySelector('app-task-form')).not.toBeNull();
  });

  it('deletes a task after confirmation', async () => {
    const confirmSpy = vi.spyOn(window, 'confirm').mockReturnValue(true);
    tasks.set([task('1')]);
    const fixture = render();

    (fixture.nativeElement as HTMLElement)
      .querySelector<HTMLButtonElement>('.task-action--danger')!
      .click();
    await fixture.whenStable();

    expect(store.remove).toHaveBeenCalledWith('1');
    confirmSpy.mockRestore();
  });

  it('does not delete when the confirm is dismissed', async () => {
    const confirmSpy = vi.spyOn(window, 'confirm').mockReturnValue(false);
    tasks.set([task('1')]);
    const fixture = render();

    (fixture.nativeElement as HTMLElement)
      .querySelector<HTMLButtonElement>('.task-action--danger')!
      .click();
    await fixture.whenStable();

    expect(store.remove).not.toHaveBeenCalled();
    confirmSpy.mockRestore();
  });

  it('signs out via the auth store', () => {
    const fixture = render();

    (fixture.nativeElement as HTMLElement)
      .querySelector<HTMLButtonElement>('.top-bar .tf-btn-ghost')!
      .click();

    expect(auth.logout).toHaveBeenCalledTimes(1);
  });
});
