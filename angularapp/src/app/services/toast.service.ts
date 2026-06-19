import { Injectable } from '@angular/core';
import { BehaviorSubject } from 'rxjs';

export type ToastType = 'success' | 'error' | 'warning' | 'info';

export interface Toast {
  id: number;
  type: ToastType;
  title: string;
  message?: string;
}

@Injectable({ providedIn: 'root' })
export class ToastService {
  private counter = 0;
  private _toasts$ = new BehaviorSubject<Toast[]>([]);
  readonly toasts$ = this._toasts$.asObservable();

  success(title: string, message?: string): void {
    this.add('success', title, message);
  }

  error(title: string, message?: string): void {
    this.add('error', title, message);
  }

  warning(title: string, message?: string): void {
    this.add('warning', title, message);
  }

  info(title: string, message?: string): void {
    this.add('info', title, message);
  }

  /** Translate an HTTP error response to a user-friendly message and show it. */
  httpError(err: { status?: number; error?: { title?: string; detail?: string; message?: string } }): void {
    const status = err?.status;
    let title = 'Something went wrong';
    let message: string | undefined;

    switch (status) {
      case 400:
        title = 'Invalid request';
        message = err?.error?.title || err?.error?.detail || 'Please check your input and try again.';
        break;
      case 401:
        title = 'Unauthorised';
        message = 'Your session may have expired. Please log in again.';
        break;
      case 403:
        title = 'Access denied';
        message = 'You do not have permission to perform this action.';
        break;
      case 404:
        title = 'Not found';
        message = 'The requested resource could not be found.';
        break;
      case 409:
        title = 'Conflict';
        message = err?.error?.detail || 'This record already exists or conflicts with an existing one.';
        break;
      case 422:
        title = 'Validation failed';
        message = err?.error?.detail || 'Please review your input.';
        break;
      case 0:
        title = 'Connection failed';
        message = 'Could not reach the server. Please check your internet connection.';
        break;
      default:
        title = `Error ${status ?? ''}`.trim();
        message = err?.error?.message || 'An unexpected error occurred. Please try again.';
    }

    this.add('error', title, message);
  }

  remove(id: number): void {
    this._toasts$.next(this._toasts$.getValue().filter(t => t.id !== id));
  }

  private add(type: ToastType, title: string, message?: string, duration = 5000): void {
    const id = ++this.counter;
    const toasts = [...this._toasts$.getValue(), { id, type, title, message }];
    this._toasts$.next(toasts);
    setTimeout(() => this.remove(id), duration);
  }
}
