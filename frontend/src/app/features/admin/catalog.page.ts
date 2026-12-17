import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormGroup, NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { toApiError } from '../../core/api/api-error';
import { CatalogStore } from '../../core/api/catalog.store';
import { ToastService } from '../../core/ui/toast.service';
import { FieldError } from '../../shared/field-error';
import { applyServerErrors } from '../../shared/validators';

@Component({
  selector: 'app-catalog-page',
  imports: [ReactiveFormsModule, FieldError],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="page-header">
      <div>
        <h1>Shelves &amp; categories</h1>
        <p class="muted">Physical locations and genres used to organise the inventory.</p>
      </div>
    </div>

    <div class="two-col">
      <section class="card">
        <h2 class="section-title">Shelves</h2>
        <ul class="simple-list">
          @for (s of catalog.shelves(); track s.id) {
            <li><span class="mono badge badge--neutral">{{ s.code }}</span> {{ s.location }}
              @if (s.description) { <small class="muted">· {{ s.description }}</small> }</li>
          }
        </ul>
        <form [formGroup]="shelfForm" (ngSubmit)="addShelf()" class="inline-form" novalidate>
          <label class="field"><span class="field__label">Code</span>
            <input class="input mono" formControlName="code" placeholder="E-01" />
            <app-field-error [control]="shelfForm.controls.code" /></label>
          <label class="field"><span class="field__label">Location</span>
            <input class="input" formControlName="location" placeholder="Floor 3 · Zone E" />
            <app-field-error [control]="shelfForm.controls.location" /></label>
          <label class="field"><span class="field__label">Description</span>
            <input class="input" formControlName="description" /></label>
          <button class="btn btn--sm" type="submit" [disabled]="saving()">Add shelf</button>
        </form>
      </section>

      <section class="card">
        <h2 class="section-title">Categories</h2>
        <ul class="simple-list">
          @for (c of catalog.categories(); track c.id) {
            <li><strong>{{ c.name }}</strong> @if (c.description) { <small class="muted">· {{ c.description }}</small> }</li>
          }
        </ul>
        <form [formGroup]="categoryForm" (ngSubmit)="addCategory()" class="inline-form" novalidate>
          <label class="field"><span class="field__label">Name</span>
            <input class="input" formControlName="name" />
            <app-field-error [control]="categoryForm.controls.name" /></label>
          <label class="field"><span class="field__label">Description</span>
            <input class="input" formControlName="description" /></label>
          <button class="btn btn--sm" type="submit" [disabled]="saving()">Add category</button>
        </form>
      </section>
    </div>
  `,
})
export class CatalogPage {
  protected readonly catalog = inject(CatalogStore);
  private readonly toast = inject(ToastService);
  private readonly fb = inject(NonNullableFormBuilder);
  protected readonly saving = signal(false);

  protected readonly shelfForm = this.fb.group({
    code: ['', [Validators.required, Validators.maxLength(20), Validators.pattern(/^[A-Za-z0-9-]+$/)]],
    location: ['', [Validators.required, Validators.maxLength(200)]],
    description: ['', [Validators.maxLength(500)]],
  });
  protected readonly categoryForm = this.fb.group({
    name: ['', [Validators.required, Validators.maxLength(100)]],
    description: ['', [Validators.maxLength(500)]],
  });

  constructor() {
    void this.catalog.ensureLoaded().catch(() => undefined);
  }

  protected async addShelf(): Promise<void> {
    if (this.shelfForm.invalid) return this.shelfForm.markAllAsTouched();
    const v = this.shelfForm.getRawValue();
    await this.save(this.shelfForm, () => this.catalog.addShelf(v.code, v.location, v.description || null), `Shelf ${v.code} added.`);
  }

  protected async addCategory(): Promise<void> {
    if (this.categoryForm.invalid) return this.categoryForm.markAllAsTouched();
    const v = this.categoryForm.getRawValue();
    await this.save(this.categoryForm, () => this.catalog.addCategory(v.name, v.description || null), `Category “${v.name}” added.`);
  }

  private async save(form: FormGroup, action: () => Promise<unknown>, message: string): Promise<void> {
    this.saving.set(true);
    try {
      await action();
      form.reset();
      this.toast.success(message);
    } catch (e) {
      const error = toApiError(e);
      if (!applyServerErrors(form, error)) this.toast.error(error.message);
    } finally {
      this.saving.set(false);
    }
  }
}
