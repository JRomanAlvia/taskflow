import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { TaskItem, TaskWrite } from './task-models';

/**
 * Typed HTTP client for the Tasks API (contracts.md). The only place that
 * touches HttpClient for tasks; components and the store call through here.
 * Relative /api paths are proxied to the backend in dev (proxy.conf.json) and
 * carry the bearer token via the auth interceptor.
 */
@Injectable({ providedIn: 'root' })
export class TasksApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/tasks';

  list(): Observable<TaskItem[]> {
    return this.http.get<TaskItem[]>(this.baseUrl);
  }

  get(id: string): Observable<TaskItem> {
    return this.http.get<TaskItem>(`${this.baseUrl}/${id}`);
  }

  create(task: TaskWrite): Observable<TaskItem> {
    return this.http.post<TaskItem>(this.baseUrl, task);
  }

  update(id: string, task: TaskWrite): Observable<TaskItem> {
    return this.http.put<TaskItem>(`${this.baseUrl}/${id}`, task);
  }

  remove(id: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }
}
