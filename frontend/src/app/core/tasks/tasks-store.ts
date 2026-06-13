import { HttpErrorResponse } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';

import { problemDetail } from '../api/api-error';
import { TaskItem, TaskWrite } from './task-models';
import { TasksApi } from './tasks-api';

/**
 * Signal-based state for the signed-in user's tasks (AuthStore is the
 * precedent). Holds the list plus load-time loading/error flags.
 *
 * Sync strategy: the API returns the full entity on create/update, so the list
 * is kept current from that returned task (prepend on create, replace in place
 * on update) and by id-removal on delete — no second GET round-trip, and the
 * server stays authoritative because we store exactly what it returned. Load
 * errors surface on `error()`; mutation errors are rethrown so the caller (the
 * form) can map 400 field errors — the list is left untouched on a failed
 * mutation.
 */
@Injectable({ providedIn: 'root' })
export class TasksStore {
  private readonly api = inject(TasksApi);

  private readonly tasksState = signal<TaskItem[]>([]);
  private readonly loadingState = signal(false);
  private readonly errorState = signal<string | null>(null);

  readonly tasks = this.tasksState.asReadonly();
  readonly loading = this.loadingState.asReadonly();
  readonly error = this.errorState.asReadonly();
  readonly isEmpty = computed(() => this.tasksState().length === 0);

  /** Loads the task list, toggling loading and capturing any failure. */
  async load(): Promise<void> {
    this.loadingState.set(true);
    this.errorState.set(null);
    try {
      this.tasksState.set(await firstValueFrom(this.api.list()));
    } catch (error) {
      this.errorState.set(this.loadErrorMessage(error));
    } finally {
      this.loadingState.set(false);
    }
  }

  /** Creates a task and prepends the returned entity to the list. */
  async create(payload: TaskWrite): Promise<void> {
    const created = await firstValueFrom(this.api.create(payload));
    this.tasksState.update((tasks) => [created, ...tasks]);
  }

  /** Updates a task and replaces the returned entity in place. */
  async update(id: string, payload: TaskWrite): Promise<void> {
    const updated = await firstValueFrom(this.api.update(id, payload));
    this.tasksState.update((tasks) => tasks.map((t) => (t.id === id ? updated : t)));
  }

  /** Deletes a task and drops it from the list. */
  async remove(id: string): Promise<void> {
    await firstValueFrom(this.api.remove(id));
    this.tasksState.update((tasks) => tasks.filter((t) => t.id !== id));
  }

  private loadErrorMessage(error: unknown): string {
    if (error instanceof HttpErrorResponse && error.status === 0) {
      return 'Could not reach the server. Check your connection and try again.';
    }
    return problemDetail(error) ?? 'Something went wrong loading your tasks. Please try again.';
  }
}
