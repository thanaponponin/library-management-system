import { Injectable, signal } from '@angular/core';

export interface Toast {
  id: number;
  kind: 'success' | 'error' | 'info';
  message: string;
}

@Injectable({ providedIn: 'root' })
export class ToastService {
  private nextId = 1;
  private readonly _toasts = signal<Toast[]>([]);
  readonly toasts = this._toasts.asReadonly();

  success(message: string): void {
    this.show('success', message);
  }
  error(message: string): void {
    this.show('error', message, 6000);
  }
  info(message: string): void {
    this.show('info', message);
  }

  dismiss(id: number): void {
    this._toasts.update((list) => list.filter((t) => t.id !== id));
  }

  private show(kind: Toast['kind'], message: string, duration = 4000): void {
    const id = this.nextId++;
    // Collapse duplicates (e.g. several parallel requests failing for the same reason).
    this._toasts.update((list) => [...list.filter((t) => t.message !== message), { id, kind, message }].slice(-4));
    setTimeout(() => this.dismiss(id), duration);
  }
}
