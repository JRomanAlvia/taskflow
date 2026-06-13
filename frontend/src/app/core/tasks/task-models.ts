/** Shapes from .agents/context/contracts.md — Tasks API. */

/** Contract status strings: API uses 'InProgress' (no space). */
export type TaskStatus = 'Pending' | 'InProgress' | 'Done';

export interface TaskItem {
  id: string;
  title: string;
  /** Nullable per the contract. */
  description: string | null;
  status: TaskStatus;
  /** ISO-8601 with offset, or null when no due date. */
  dueDate: string | null;
  createdAt: string;
  updatedAt: string;
}

/**
 * Write payload shared by create (POST) and full-replace update (PUT) — the
 * contract gives them the same body. Optional fields are omitted or null when
 * empty.
 */
export interface TaskWrite {
  title: string;
  description?: string | null;
  status: TaskStatus;
  dueDate?: string | null;
}
