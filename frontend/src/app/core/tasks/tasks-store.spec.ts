import { TestBed } from '@angular/core/testing';
import { Subject, of, throwError } from 'rxjs';
import { vi } from 'vitest';

import { HttpErrorResponse } from '@angular/common/http';
import { TaskItem, TaskWrite } from './task-models';
import { TasksApi } from './tasks-api';
import { TasksStore } from './tasks-store';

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

describe('TasksStore', () => {
  let store: TasksStore;
  let api: {
    list: ReturnType<typeof vi.fn>;
    create: ReturnType<typeof vi.fn>;
    update: ReturnType<typeof vi.fn>;
    remove: ReturnType<typeof vi.fn>;
  };

  beforeEach(() => {
    api = {
      list: vi.fn(() => of([task('1'), task('2')])),
      create: vi.fn(),
      update: vi.fn(),
      remove: vi.fn(),
    };
    TestBed.configureTestingModule({
      providers: [TasksStore, { provide: TasksApi, useValue: api }],
    });
    store = TestBed.inject(TasksStore);
  });

  it('loads tasks and exposes them, clearing loading', async () => {
    await store.load();

    expect(api.list).toHaveBeenCalledTimes(1);
    expect(store.tasks().map((t) => t.id)).toEqual(['1', '2']);
    expect(store.loading()).toBe(false);
    expect(store.error()).toBeNull();
  });

  it('sets loading while a load is in flight', () => {
    const subject = new Subject<TaskItem[]>();
    api.list.mockReturnValue(subject.asObservable());

    const done = store.load();
    expect(store.loading()).toBe(true);

    subject.next([task('1')]);
    subject.complete();
    return done.then(() => expect(store.loading()).toBe(false));
  });

  it('surfaces a load failure as an error message and clears loading', async () => {
    api.list.mockReturnValue(throwError(() => new HttpErrorResponse({ status: 500 })));

    await store.load();

    expect(store.error()).not.toBeNull();
    expect(store.loading()).toBe(false);
    expect(store.tasks()).toEqual([]);
  });

  it('prepends a created task to the list', async () => {
    await store.load();
    const created = task('3', { title: 'Fresh' });
    api.create.mockReturnValue(of(created));

    const payload: TaskWrite = { title: 'Fresh', status: 'Pending' };
    await store.create(payload);

    expect(api.create).toHaveBeenCalledWith(payload);
    expect(store.tasks().map((t) => t.id)).toEqual(['3', '1', '2']);
  });

  it('replaces an updated task in place', async () => {
    await store.load();
    const updated = task('1', { title: 'Renamed', status: 'Done' });
    api.update.mockReturnValue(of(updated));

    await store.update('1', { title: 'Renamed', status: 'Done' });

    expect(api.update).toHaveBeenCalledWith('1', { title: 'Renamed', status: 'Done' });
    const first = store.tasks().find((t) => t.id === '1');
    expect(first).toEqual(updated);
    expect(store.tasks()).toHaveLength(2);
  });

  it('removes a deleted task from the list', async () => {
    await store.load();
    api.remove.mockReturnValue(of(undefined));

    await store.remove('1');

    expect(api.remove).toHaveBeenCalledWith('1');
    expect(store.tasks().map((t) => t.id)).toEqual(['2']);
  });

  it('rethrows a mutation error so the caller can map field errors, list untouched', async () => {
    await store.load();
    api.update.mockReturnValue(throwError(() => new HttpErrorResponse({ status: 400 })));

    await expect(store.update('1', { title: '', status: 'Pending' })).rejects.toBeInstanceOf(
      HttpErrorResponse,
    );
    // The list is left as-is; the form surfaces the validation error.
    expect(store.tasks().find((t) => t.id === '1')?.title).toBe('Task 1');
  });
});
