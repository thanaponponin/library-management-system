import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { NonNullableFormBuilder, ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, Params, Router, RouterLink } from '@angular/router';
import { catchError, debounceTime, map, merge, of, switchMap, tap } from 'rxjs';
import { toApiError } from '../../core/api/api-error';
import { CatalogStore } from '../../core/api/catalog.store';
import { BooksApi } from '../../core/api/library-api';
import { AuthStore } from '../../core/auth/auth.store';
import { AvailabilityStatus, Book, BookQuery, BookSortField, PagedResult, Recommendation, SortDirection } from '../../core/models';
import { Pagination } from '../../shared/pagination';
import { StatusBadge } from '../../shared/status-badge';

const PAGE_SIZE = 10;

/** Reads the search state from the URL so filters survive refresh, back/forward and sharing. */
function queryFromParams(p: Params): BookQuery {
  const num = (v: unknown) => (v === undefined || v === '' ? undefined : Number(v));
  return {
    search: p['search'] || undefined,
    author: p['author'] || undefined,
    isbn: p['isbn'] || undefined,
    publisher: p['publisher'] || undefined,
    categoryId: num(p['categoryId']),
    shelfId: num(p['shelfId']),
    status: (p['status'] as AvailabilityStatus) || undefined,
    yearFrom: num(p['yearFrom']),
    yearTo: num(p['yearTo']),
    sortBy: (p['sortBy'] as BookSortField) || 'Title',
    sortDirection: (p['sortDirection'] as SortDirection) || 'Asc',
    page: num(p['page']) ?? 1,
    pageSize: PAGE_SIZE,
  };
}

@Component({
  selector: 'app-book-list-page',
  imports: [ReactiveFormsModule, RouterLink, Pagination, StatusBadge],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './book-list.page.html',
})
export class BookListPage {
  private readonly api = inject(BooksApi);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  protected readonly auth = inject(AuthStore);
  protected readonly catalog = inject(CatalogStore);

  protected readonly showAdvanced = signal(false);
  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);
  protected readonly result = signal<PagedResult<Book> | null>(null);
  protected readonly recommendations = signal<Recommendation[]>([]);

  protected readonly query = toSignal(this.route.queryParams.pipe(map(queryFromParams)), {
    initialValue: queryFromParams({}),
  });
  protected readonly hasFilters = computed(() => {
    const { sortBy, sortDirection, page, pageSize, ...filters } = this.query();
    return Object.values(filters).some((v) => v !== undefined);
  });

  protected readonly filters = inject(NonNullableFormBuilder).group({
    search: [''],
    author: [''],
    isbn: [''],
    publisher: [''],
    categoryId: [''],
    shelfId: [''],
    status: [''],
    yearFrom: [''],
    yearTo: [''],
    sort: ['Title:Asc'],
  });

  constructor() {
    void this.catalog.ensureLoaded().catch(() => undefined);

    // URL -> form (without echoing back) and URL -> results (latest request wins).
    this.route.queryParams
      .pipe(
        map(queryFromParams),
        tap((q) => this.syncForm(q)),
        tap(() => {
          this.loading.set(true);
          this.error.set(null);
        }),
        switchMap((q) =>
          this.api.search(q).pipe(
            catchError((e) => {
              this.error.set(toApiError(e).message);
              return of(null);
            }),
          ),
        ),
        takeUntilDestroyed(),
      )
      .subscribe((result) => {
        this.result.set(result);
        this.loading.set(false);
      });

    // Search-as-you-type (debounced); the quick selects apply immediately; advanced filters apply on submit.
    this.filters.controls.search.valueChanges
      .pipe(debounceTime(350), takeUntilDestroyed())
      .subscribe(() => this.apply());
    const c = this.filters.controls;
    merge(c.categoryId.valueChanges, c.status.valueChanges, c.sort.valueChanges)
      .pipe(takeUntilDestroyed())
      .subscribe(() => this.apply());

    this.api.recommendations(4).pipe(catchError(() => of([]))).subscribe((r) => this.recommendations.set(r));
  }

  protected apply(page = 1): void {
    const v = this.filters.getRawValue();
    const [sortBy, sortDirection] = v.sort.split(':');
    const params: Params = {
      search: v.search.trim() || null,
      author: v.author.trim() || null,
      isbn: v.isbn.trim() || null,
      publisher: v.publisher.trim() || null,
      categoryId: v.categoryId || null,
      shelfId: v.shelfId || null,
      status: v.status || null,
      yearFrom: v.yearFrom || null,
      yearTo: v.yearTo || null,
      sortBy: sortBy === 'Title' ? null : sortBy,
      sortDirection: sortDirection === 'Asc' ? null : sortDirection,
      page: page > 1 ? page : null,
    };
    void this.router.navigate([], { queryParams: params, queryParamsHandling: 'replace' });
  }

  protected clear(): void {
    void this.router.navigate([], { queryParams: {} });
  }

  protected goToPage(page: number): void {
    this.apply(page);
    window.scrollTo({ top: 0, behavior: 'smooth' });
  }

  private syncForm(q: BookQuery): void {
    const s = (v: unknown) => (v === undefined ? '' : String(v));
    this.filters.setValue(
      {
        search: s(q.search),
        author: s(q.author),
        isbn: s(q.isbn),
        publisher: s(q.publisher),
        categoryId: s(q.categoryId),
        shelfId: s(q.shelfId),
        status: s(q.status),
        yearFrom: s(q.yearFrom),
        yearTo: s(q.yearTo),
        sort: `${q.sortBy}:${q.sortDirection}`,
      },
      { emitEvent: false },
    );
    if (q.author || q.isbn || q.publisher || q.shelfId || q.yearFrom || q.yearTo) this.showAdvanced.set(true);
  }
}
