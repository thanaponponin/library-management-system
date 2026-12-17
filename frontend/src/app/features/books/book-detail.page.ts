import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, effect, inject, input, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { Observable, Subject, catchError, debounceTime, distinctUntilChanged, finalize, of, switchMap } from 'rxjs';
import { toApiError } from '../../core/api/api-error';
import { AdminApi, BooksApi, LoansApi } from '../../core/api/library-api';
import { AuthStore } from '../../core/auth/auth.store';
import { BookDetail, UserSummary } from '../../core/models';
import { ConfirmService } from '../../core/ui/confirm.service';
import { ToastService } from '../../core/ui/toast.service';
import { StatusBadge } from '../../shared/status-badge';

@Component({
  selector: 'app-book-detail-page',
  imports: [RouterLink, DatePipe, ReactiveFormsModule, StatusBadge],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './book-detail.page.html',
})
export class BookDetailPage {
  private readonly books = inject(BooksApi);
  private readonly loans = inject(LoansApi);
  private readonly admin = inject(AdminApi);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);
  private readonly confirm = inject(ConfirmService);
  protected readonly auth = inject(AuthStore);

  /** Bound from the route parameter (withComponentInputBinding). */
  readonly id = input.required<string>();

  protected readonly detail = signal<BookDetail | null>(null);
  protected readonly loading = signal(true);
  protected readonly notFound = signal(false);
  protected readonly busy = signal(false);
  protected readonly actionError = signal<string | null>(null);

  protected readonly book = computed(() => this.detail()?.book ?? null);
  protected readonly canBorrow = computed(() => {
    const d = this.detail();
    return !!d && d.book.availableCopies > 0 && !d.borrowedByCurrentUser;
  });

  // Librarian: assign to a member.
  protected readonly memberSearch = new FormControl('', { nonNullable: true });
  protected readonly loanDays = new FormControl(14, {
    nonNullable: true,
    validators: [Validators.required, Validators.min(1), Validators.max(90)],
  });
  protected readonly memberResults = signal<UserSummary[]>([]);
  protected readonly selectedMember = signal<UserSummary | null>(null);
  private readonly reload$ = new Subject<void>();

  constructor() {
    effect(() => {
      this.id(); // reload whenever the route id changes
      this.reload$.next();
    });
    this.reload$
      .pipe(
        switchMap(() => {
          this.loading.set(true);
          return this.books.get(Number(this.id())).pipe(
            catchError((e) => {
              const error = toApiError(e);
              if (error.status === 404) this.notFound.set(true);
              else this.actionError.set(error.message);
              return of(null);
            }),
          );
        }),
        takeUntilDestroyed(),
      )
      .subscribe((d) => {
        this.detail.set(d);
        this.loading.set(false);
      });

    this.memberSearch.valueChanges
      .pipe(
        debounceTime(300),
        distinctUntilChanged(),
        switchMap((term) =>
          term.trim().length < 2
            ? of([])
            : this.admin.users({ search: term.trim(), pageSize: 8 }).pipe(
                switchMap((r) => of(r.items)),
                catchError(() => of([])),
              ),
        ),
        takeUntilDestroyed(),
      )
      .subscribe((users) => this.memberResults.set(users));
  }

  protected borrow(): void {
    const book = this.book();
    if (!book) return;
    this.run(this.loans.borrow(book.id), `You borrowed “${book.title}”. Enjoy!`);
  }

  protected async returnLoan(loanId: number, who: string): Promise<void> {
    const ok = await this.confirm.ask({
      title: 'Return book',
      message: `Record the return of “${this.book()?.title}” from ${who}?`,
      confirmText: 'Return book',
    });
    if (ok) this.run(this.loans.return(loanId), 'Return recorded. The copy is back in the inventory.');
  }

  protected selectMember(member: UserSummary): void {
    this.selectedMember.set(member);
    this.memberResults.set([]);
    this.memberSearch.setValue(member.fullName, { emitEvent: false });
  }

  protected assign(): void {
    const book = this.book();
    const member = this.selectedMember();
    if (!book || !member || this.loanDays.invalid) return;
    this.run(
      this.loans.assign(book.id, member.id, this.loanDays.value),
      `“${book.title}” assigned to ${member.fullName}.`,
      () => {
        this.selectedMember.set(null);
        this.memberSearch.setValue('', { emitEvent: false });
      },
    );
  }

  protected async remove(): Promise<void> {
    const book = this.book();
    if (!book) return;
    const ok = await this.confirm.ask({
      title: 'Remove book',
      message: `Remove “${book.title}” from the inventory? Its borrowing history is kept.`,
      confirmText: 'Remove',
      danger: true,
    });
    if (!ok) return;
    this.busy.set(true);
    this.books.delete(book.id).pipe(finalize(() => this.busy.set(false))).subscribe({
      next: () => {
        this.toast.success(`“${book.title}” was removed from the inventory.`);
        void this.router.navigate(['/books']);
      },
      error: (e) => this.actionError.set(toApiError(e).message),
    });
  }

  private run(action: Observable<unknown>, successMessage: string, after?: () => void): void {
    this.busy.set(true);
    this.actionError.set(null);
    action.pipe(finalize(() => this.busy.set(false))).subscribe({
      next: () => {
        this.toast.success(successMessage);
        after?.();
        this.reload$.next();
      },
      error: (e) => {
        this.actionError.set(toApiError(e).message);
        this.reload$.next(); // availability may have changed meanwhile
      },
    });
  }
}
