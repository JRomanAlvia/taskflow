import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';

import { dueDisplay } from '../../core/tasks/task-date';
import { TaskItem, TaskStatus } from '../../core/tasks/task-models';
import { TASK_STATUSES, statusMeta } from '../../core/tasks/task-status';

/**
 * One task in the dashboard list (per design/TaskFlow.html): status accent +
 * inline status select, title, colour-coded due date, edit/delete actions.
 * Presentational — it emits intents; the dashboard owns the store calls.
 */
@Component({
  selector: 'app-task-row',
  templateUrl: './task-row.html',
  styleUrl: './task-row.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class TaskRow {
  readonly task = input.required<TaskItem>();

  readonly statusChange = output<TaskStatus>();
  readonly edit = output<void>();
  readonly remove = output<void>();

  protected readonly statuses = TASK_STATUSES;
  protected readonly meta = computed(() => statusMeta(this.task().status));
  protected readonly isDone = computed(() => this.task().status === 'Done');
  protected readonly due = computed(() => dueDisplay(this.task().dueDate, this.isDone()));

  protected onStatusChange(value: string): void {
    this.statusChange.emit(value as TaskStatus);
  }
}
