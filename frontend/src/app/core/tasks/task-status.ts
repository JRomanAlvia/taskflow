import { TaskStatus } from './task-models';

/**
 * Single source of truth for status presentation (DRY). The API uses the
 * contract strings ('InProgress'); the UI shows a human label ('In Progress')
 * and colour-codes via the CSS-variable group keyed here. Colours match
 * design.md: Pending amber, In Progress blue, Done green.
 */
export interface TaskStatusMeta {
  readonly status: TaskStatus;
  /** Display label (note the space in 'In Progress'). */
  readonly label: string;
  /** Suffix for the .tf-status--{key} colour classes in the dashboard styles. */
  readonly key: 'pending' | 'in-progress' | 'done';
}

export const TASK_STATUS_META: Readonly<Record<TaskStatus, TaskStatusMeta>> = {
  Pending: { status: 'Pending', label: 'Pending', key: 'pending' },
  InProgress: { status: 'InProgress', label: 'In Progress', key: 'in-progress' },
  Done: { status: 'Done', label: 'Done', key: 'done' },
};

/** Ordered for selects, filter chips, and status sorting. */
export const TASK_STATUSES: readonly TaskStatusMeta[] = [
  TASK_STATUS_META.Pending,
  TASK_STATUS_META.InProgress,
  TASK_STATUS_META.Done,
];

export function statusMeta(status: TaskStatus): TaskStatusMeta {
  return TASK_STATUS_META[status];
}
