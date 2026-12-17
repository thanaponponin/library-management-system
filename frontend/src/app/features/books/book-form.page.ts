import { ChangeDetectionStrategy, Component, OnInit, computed, inject, input, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { Observable, finalize } from 'rxjs';
import { toApiError } from '../../core/api/api-error';
import { CatalogStore } from '../../core/api/catalog.store';
import { BooksApi } from '../../core/api/library-api';
import { Book, BookRequest } from '../../core/models';
import { ToastService } from '../../core/ui/toast.service';
import { FieldError } from '../../shared/field-error';
import { applyServerErrors, isbnValidator, selectedIdValidator } from '../../shared/validators';

const MAX_YEAR = new Date().getFullYear() + 1;

/** Create and edit share one form; the route decides which (an `id` param means edit). */
@Component({
  selector: 'app-book-form-page',
  imports: [ReactiveFormsModule, RouterLink, FieldError],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './book-form.page.html',
})
export class BookFormPage implements OnInit {
  private readonly api = inject(BooksApi);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);
  protected readonly catalog = inject(CatalogStore);

  readonly id = input<string>();
  protected readonly isEdit = computed(() => !!this.id());
  protected readonly loading = signal(false);
  protected readonly saving = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly copiesOnLoan = signal(0);
  protected readonly maxYear = MAX_YEAR;

  protected readonly form = inject(NonNullableFormBuilder).group({
    isbn: ['', [Validators.required, isbnValidator]],
    title: ['', [Validators.required, Validators.maxLength(300)]],
    author: ['', [Validators.required, Validators.maxLength(200)]],
    publisher: ['', [Validators.required, Validators.maxLength(200)]],
    publicationYear: [new Date().getFullYear(), [Validators.required, Validators.min(1450), Validators.max(MAX_YEAR)]],
    categoryId: [0, [selectedIdValidator]],
    shelfId: [0, [selectedIdValidator]],
    totalCopies: [1, [Validators.required, Validators.min(1), Validators.max(1000)]],
    description: ['', [Validators.maxLength(2000)]],
  });

  ngOnInit(): void {
    this.catalog.ensureLoaded().catch((e) => this.error.set(toApiError(e).message));
    const id = this.id();
    if (!id) return;

    this.loading.set(true);
    this.api.get(Number(id)).pipe(finalize(() => this.loading.set(false))).subscribe({
      next: ({ book }) => this.patch(book),
      error: (e) => this.error.set(toApiError(e).message),
    });
  }

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const v = this.form.getRawValue();
    const request: BookRequest = {
      ...v,
      categoryId: Number(v.categoryId),
      shelfId: Number(v.shelfId),
      description: v.description.trim() || null,
    };
    const id = this.id();
    const save$: Observable<Book> = id ? this.api.update(Number(id), request) : this.api.create(request);

    this.saving.set(true);
    this.error.set(null);
    save$.pipe(finalize(() => this.saving.set(false))).subscribe({
      next: (book) => {
        this.toast.success(id ? 'Book updated.' : `“${book.title}” added to the inventory.`);
        void this.router.navigate(['/books', book.id]);
      },
      error: (e) => {
        const error = toApiError(e);
        if (!applyServerErrors(this.form, error)) this.error.set(error.message);
      },
    });
  }

  private patch(book: Book): void {
    this.copiesOnLoan.set(book.totalCopies - book.availableCopies);
    this.form.controls.totalCopies.addValidators(Validators.min(Math.max(1, this.copiesOnLoan())));
    this.form.setValue({
      isbn: book.isbn,
      title: book.title,
      author: book.author,
      publisher: book.publisher,
      publicationYear: book.publicationYear,
      categoryId: book.categoryId,
      shelfId: book.shelfId,
      totalCopies: book.totalCopies,
      description: book.description ?? '',
    });
  }
}
