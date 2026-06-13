import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  signal,
  viewChild,
} from '@angular/core';

import { AuthStore } from '../../core/auth/auth-store';
import { TaskItem, TaskStatus, TaskWrite } from '../../core/tasks/task-models';
import { TASK_STATUSES } from '../../core/tasks/task-status';
import { TasksStore } from '../../core/tasks/tasks-store';
import { TaskForm } from './task-form';
import { TaskRow } from './task-row';

type StatusFilter = 'all' | TaskStatus;

interface FilterChip {
  readonly key: StatusFilter;
  readonly label: string;
  readonly count: number;
  /** undefined for the All chip (no status colour). */
  readonly statusKey?: string;
}

/**
 * Tasks dashboard (per design/TaskFlow.html): the signed-in user's tasks as a
 * compact list with status colour-coding, inline status change, status filter
 * chips, and a create/edit dialog. Owns the dialog open/close state and
 * delegates all data work to TasksStore; rows and the form are presentational.
 */
@Component({
  selector: 'app-dashboard-page',
  imports: [TaskRow, TaskForm],
  templateUrl: './dashboard-page.html',
  styleUrl: './dashboard-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DashboardPage {
  protected readonly auth = inject(AuthStore);
  protected readonly store = inject(TasksStore);

  private readonly form = viewChild(TaskForm);

  protected readonly statuses = TASK_STATUSES;

  protected readonly filter = signal<StatusFilter>('all');

  /** Dialog state: closed (null), creating ('new'), or editing a task. */
  protected readonly editing = signal<'new' | TaskItem | null>(null);
  protected readonly saving = signal(false);

  protected readonly dialogTask = computed(() => {
    const editing = this.editing();
    return editing === null || editing === 'new' ? null : editing;
  });
  protected readonly dialogOpen = computed(() => this.editing() !== null);

  protected readonly filterChips = computed<FilterChip[]>(() => {
    const tasks = this.store.tasks();
    const counts: Record<TaskStatus, number> = { Pending: 0, InProgress: 0, Done: 0 };
    for (const task of tasks) {
      counts[task.status]++;
    }
    return [
      { key: 'all', label: 'All', count: tasks.length },
      ...this.statuses.map((meta) => ({
        key: meta.status,
        label: meta.label,
        count: counts[meta.status],
        statusKey: meta.key,
      })),
    ];
  });

  /** The loaded tasks narrowed to the active status chip. */
  protected readonly visibleTasks = computed(() => {
    const filter = this.filter();
    if (filter === 'all') {
      return this.store.tasks();
    }
    return this.store.tasks().filter((task) => task.status === filter);
  });

  protected readonly showEmpty = computed(
    () => !this.store.loading() && this.visibleTasks().length === 0,
  );

  protected readonly summaryLine = computed(() => {
    const tasks = this.store.tasks();
    if (tasks.length === 0) {
      return 'Nothing here yet — add your first task.';
    }
    const inProgress = tasks.filter((t) => t.status === 'InProgress').length;
    const done = tasks.filter((t) => t.status === 'Done').length;
    return `${tasks.length} task${tasks.length === 1 ? '' : 's'} · ${inProgress} in progress · ${done} done`;
  });

  protected readonly skeletons = [0, 1, 2, 3, 4];

  constructor() {
    void this.auth.loadCurrentUser();
    void this.store.load();
  }

  protected signOut(): void {
    this.auth.logout();
  }

  protected setFilter(filter: StatusFilter): void {
    this.filter.set(filter);
  }

  protected clearFilter(): void {
    this.filter.set('all');
  }

  protected openCreate(): void {
    this.editing.set('new');
  }

  protected openEdit(task: TaskItem): void {
    this.editing.set(task);
  }

  protected closeDialog(): void {
    if (!this.saving()) {
      this.editing.set(null);
    }
  }

  /** Persists the dialog payload (create or edit) and closes on success. */
  protected async onSave(payload: TaskWrite): Promise<void> {
    const editing = this.editing();
    if (editing === null) {
      return;
    }
    this.saving.set(true);
    try {
      if (editing === 'new') {
        await this.store.create(payload);
      } else {
        await this.store.update(editing.id, payload);
      }
      this.editing.set(null);
    } catch (error) {
      this.form()?.applyServerError(error);
    } finally {
      this.saving.set(false);
    }
  }

  /** Inline status change from a row — a full-replace PUT with the new status. */
  protected async onStatusChange(task: TaskItem, status: TaskStatus): Promise<void> {
    if (status === task.status) {
      return;
    }
    await this.store.update(task.id, {
      title: task.title,
      description: task.description,
      status,
      dueDate: task.dueDate,
    });
  }

  protected async onDelete(task: TaskItem): Promise<void> {
    if (confirm(`Delete "${task.title}"? This cannot be undone.`)) {
      await this.store.remove(task.id);
    }
  }
}
