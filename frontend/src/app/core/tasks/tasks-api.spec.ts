import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';

import { TaskItem, TaskWrite } from './task-models';
import { TasksApi } from './tasks-api';

function sampleTask(overrides: Partial<TaskItem> = {}): TaskItem {
  return {
    id: '11111111-1111-1111-1111-111111111111',
    title: 'Write the report',
    description: 'Quarterly numbers',
    status: 'Pending',
    dueDate: '2026-06-20T00:00:00+00:00',
    createdAt: '2026-06-12T09:00:00+00:00',
    updatedAt: '2026-06-12T09:00:00+00:00',
    ...overrides,
  };
}

describe('TasksApi', () => {
  let api: TasksApi;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    api = TestBed.inject(TasksApi);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('GETs /api/tasks and returns the list', () => {
    let result: TaskItem[] | undefined;
    api.list().subscribe((r) => (result = r));

    const req = http.expectOne('/api/tasks');
    expect(req.request.method).toBe('GET');
    const tasks = [sampleTask()];
    req.flush(tasks);

    expect(result).toEqual(tasks);
  });

  it('GETs /api/tasks/{id} for a single task', () => {
    let result: TaskItem | undefined;
    const task = sampleTask();
    api.get(task.id).subscribe((r) => (result = r));

    const req = http.expectOne(`/api/tasks/${task.id}`);
    expect(req.request.method).toBe('GET');
    req.flush(task);

    expect(result).toEqual(task);
  });

  it('POSTs the write payload to /api/tasks and returns the created task', () => {
    const payload: TaskWrite = {
      title: 'New task',
      description: 'details',
      status: 'InProgress',
      dueDate: '2026-07-01T00:00:00+00:00',
    };
    let result: TaskItem | undefined;
    api.create(payload).subscribe((r) => (result = r));

    const req = http.expectOne('/api/tasks');
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(payload);
    const created = sampleTask({ ...payload });
    req.flush(created, { status: 201, statusText: 'Created' });

    expect(result).toEqual(created);
  });

  it('PUTs the write payload to /api/tasks/{id} and returns the updated task', () => {
    const id = '22222222-2222-2222-2222-222222222222';
    const payload: TaskWrite = { title: 'Edited', status: 'Done', description: null, dueDate: null };
    let result: TaskItem | undefined;
    api.update(id, payload).subscribe((r) => (result = r));

    const req = http.expectOne(`/api/tasks/${id}`);
    expect(req.request.method).toBe('PUT');
    expect(req.request.body).toEqual(payload);
    const updated = sampleTask({ id, title: 'Edited', status: 'Done', description: null, dueDate: null });
    req.flush(updated);

    expect(result).toEqual(updated);
  });

  it('DELETEs /api/tasks/{id} and completes on 204', () => {
    const id = '33333333-3333-3333-3333-333333333333';
    let completed = false;
    api.remove(id).subscribe({ complete: () => (completed = true) });

    const req = http.expectOne(`/api/tasks/${id}`);
    expect(req.request.method).toBe('DELETE');
    req.flush(null, { status: 204, statusText: 'No Content' });

    expect(completed).toBe(true);
  });

  it('surfaces a 404 from DELETE as an error', () => {
    const id = '44444444-4444-4444-4444-444444444444';
    let status: number | undefined;
    api.remove(id).subscribe({ error: (e) => (status = e.status) });

    const req = http.expectOne(`/api/tasks/${id}`);
    req.flush(null, { status: 404, statusText: 'Not Found' });

    expect(status).toBe(404);
  });
});
