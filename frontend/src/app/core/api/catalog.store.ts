import { Injectable, computed, inject, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { Category, Shelf } from '../models';
import { CatalogApi } from './library-api';

/**
 * Reference data shared by many screens. Loaded once per session and kept in signals,
 * so filters and forms read it synchronously and never re-fetch it.
 */
@Injectable({ providedIn: 'root' })
export class CatalogStore {
  private readonly api = inject(CatalogApi);
  private readonly _categories = signal<Category[]>([]);
  private readonly _shelves = signal<Shelf[]>([]);
  private loading: Promise<void> | null = null;

  readonly categories = this._categories.asReadonly();
  readonly shelves = this._shelves.asReadonly();
  readonly loaded = computed(() => this._categories().length > 0);

  ensureLoaded(): Promise<void> {
    this.loading ??= Promise.all([firstValueFrom(this.api.categories()), firstValueFrom(this.api.shelves())])
      .then(([categories, shelves]) => {
        this._categories.set(categories);
        this._shelves.set(shelves);
      })
      .catch((error) => {
        this.loading = null; // allow a retry
        throw error;
      });
    return this.loading;
  }

  async addCategory(name: string, description: string | null): Promise<Category> {
    const created = await firstValueFrom(this.api.createCategory(name, description));
    this._categories.update((list) => [...list, created].sort((a, b) => a.name.localeCompare(b.name)));
    return created;
  }

  async addShelf(code: string, location: string, description: string | null): Promise<Shelf> {
    const created = await firstValueFrom(this.api.createShelf(code, location, description));
    this._shelves.update((list) => [...list, created].sort((a, b) => a.code.localeCompare(b.code)));
    return created;
  }

  reset(): void {
    this.loading = null;
    this._categories.set([]);
    this._shelves.set([]);
  }
}
