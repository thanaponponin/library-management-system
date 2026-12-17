import { Directive, inject, signal } from '@angular/core';
import { Observable, Subject, catchError, of, switchMap } from 'rxjs';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { toApiError } from '../../core/api/api-error';
import { LoansApi } from '../../core/api/library-api';
import { Loan, LoanQuery, PagedResult } from '../../core/models';
import { ConfirmService } from '../../core/ui/confirm.service';
import { ToastService } from '../../core/ui/toast.service';

/**
 * Shared state and behaviour for paged loan lists: query signal, loading/error state,
 * cancel-previous loading, and the return action.
 */
@Directive()
export abstract class LoanListBase {
  protected readonly loansApi = inject(LoansApi);
  private readonly toast = inject(ToastService);
  private readonly confirm = inject(ConfirmService);

  protected readonly query = signal<LoanQuery>({ page: 1, pageSize: 10 });
  protected readonly result = signal<PagedResult<Loan> | null>(null);
  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);
  protected readonly busyId = signal<number | null>(null);
  private readonly load$ = new Subject<LoanQuery>();

  protected abstract fetch(query: LoanQuery): Observable<PagedResult<Loan>>;

  constructor() {
    this.load$
      .pipe(
        switchMap((q) => {
          this.loading.set(true);
          this.error.set(null);
          return this.fetch(q).pipe(
            catchError((e) => {
              this.error.set(toApiError(e).message);
              return of(null);
            }),
          );
        }),
        takeUntilDestroyed(),
      )
      .subscribe((r) => {
        this.result.set(r);
        this.loading.set(false);
      });
  }

  protected update(patch: Partial<LoanQuery>): void {
    this.query.update((q) => ({ ...q, page: 1, ...patch }));
    this.load$.next(this.query());
  }

  protected reload(): void {
    this.load$.next(this.query());
  }

  protected async returnLoan(loan: Loan): Promise<void> {
    const ok = await this.confirm.ask({
      title: 'Return book',
      message: `Record the return of “${loan.bookTitle}” borrowed by ${loan.userFullName}?`,
      confirmText: 'Return book',
    });
    if (!ok) return;
    this.busyId.set(loan.id);
    this.loansApi.return(loan.id).subscribe({
      next: () => {
        this.toast.success(`“${loan.bookTitle}” returned.`);
        this.busyId.set(null);
        this.reload();
      },
      error: (e) => {
        this.toast.error(toApiError(e).message);
        this.busyId.set(null);
        this.reload();
      },
    });
  }
}
