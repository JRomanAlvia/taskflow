import { NgTemplateOutlet } from '@angular/common';
import {
  afterNextRender,
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  ElementRef,
  inject,
  input,
  output,
  signal,
  viewChild,
} from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';

import { validationErrors } from '../../core/api/api-error';
import { fromDateInputValue, toDateInputValue } from '../../core/tasks/task-date';
import { TaskItem, TaskWrite } from '../../core/tasks/task-models';
import { TASK_STATUSES } from '../../core/tasks/task-status';

/**
 * Create/edit task dialog (per design/TaskFlow.html — a modal over the
 * dashboard). Presentational: it owns the form and validation, emits the write
 * payload on save, and accepts a server 400 `errors` dict to map onto fields.
 * The dashboard owns the store call and closing.
 */
@Component({
  selector: 'app-task-form',
  imports: [ReactiveFormsModule, NgTemplateOutlet],
  templateUrl: './task-form.html',
  styleUrl: './task-form.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    '(keydown.escape)': 'onCancel()',
  },
})
export class TaskForm {
  private readonly fb = inject(NonNullableFormBuilder);

  private readonly titleInput = viewChild<ElementRef<HTMLInputElement>>('titleInput');

  /** The task being edited, or null/undefined to create a new one. */
  readonly task = input<TaskItem | null>(null);
  /** Whether a save is in flight (disables the buttons, shows the spinner). */
  readonly saving = input(false);

  /** Emits the write payload when the form is valid and submitted. */
  readonly save = output<TaskWrite>();
  readonly cancel = output<void>();

  protected readonly statuses = TASK_STATUSES;
  protected readonly isEdit = computed(() => this.task() !== null);

  protected readonly form = this.fb.group({
    title: ['', Validators.required],
    description: [''],
    status: ['Pending' as TaskWrite['status'], Validators.required],
    dueDate: [''],
  });

  protected readonly submitted = signal(false);
  /** 400 validation errors keyed by camelCase API field (contracts.md). */
  protected readonly serverFieldErrors = signal<Record<string, string[]>>({});

  constructor() {
    // The task input arrives after construction; prefill once it resolves. The
    // dialog is created fresh per open, so this runs at most once per instance.
    effect(() => {
      const task = this.task();
      if (task) {
        this.form.setValue({
          title: task.title,
          description: task.description ?? '',
          status: task.status,
          dueDate: toDateInputValue(task.dueDate),
        });
      }
    });

    // The dialog is created fresh each open, so move focus to the title field
    // once it has rendered — the natural first stop for keyboard users.
    afterNextRender(() => this.titleInput()?.nativeElement.focus());
  }

  /** Server message first (defense in depth), then the client-side required check. */
  protected titleError(): string | null {
    const serverMessage = this.serverFieldErrors()['title']?.[0];
    if (serverMessage) {
      return serverMessage;
    }
    const control = this.form.controls.title;
    if ((this.submitted() || control.touched) && control.hasError('required')) {
      return 'A title is required.';
    }
    return null;
  }

  /** Server-mapped messages for the other fields (no client rule beyond title). */
  protected serverError(field: 'description' | 'status' | 'dueDate'): string | null {
    return this.serverFieldErrors()[field]?.[0] ?? null;
  }

  /** Lets the dashboard hand back a failed-save error to map onto fields. */
  applyServerError(error: unknown): void {
    this.serverFieldErrors.set(validationErrors(error) ?? {});
  }

  protected onSubmit(): void {
    this.submitted.set(true);
    this.serverFieldErrors.set({});
    if (this.form.invalid) {
      return;
    }
    const raw = this.form.getRawValue();
    const description = raw.description.trim();
    this.save.emit({
      title: raw.title.trim(),
      description: description.length > 0 ? description : null,
      status: raw.status,
      dueDate: fromDateInputValue(raw.dueDate),
    });
  }

  protected onCancel(): void {
    this.cancel.emit();
  }
}
