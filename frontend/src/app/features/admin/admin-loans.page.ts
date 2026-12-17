import { ChangeDetectionStrategy, Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { Observable } from 'rxjs';
import { Loan, LoanQuery, LoanState, PagedResult } from '../../core/models';
import { Pagination } from '../../shared/pagination';
import { LoanListBase } from '../loans/loan-list.base';
import { LoanTable } from '../loans/loan-table';

@Component({
  selector: 'app-admin-loans-page',
  imports: [FormsModule, LoanTable, Pagination],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="page-header">
      <div>
        <h1>Transactions</h1>
        <p class="muted">Every borrowing and return. Process returns at the desk from here.</p>
      </div>
    </div>

    <form class="card filters" (ngSubmit)="update({ search: search || undefined, borrowedFrom: from || undefined, borrowedTo: to || undefined })">
      <div class="filters__row">
        <label class="field filters__search">
          <span class="sr-only">Search</span>
          <input class="input" type="search" name="search" [(ngModel)]="search" placeholder="Book title, ISBN, member name or username" />
        </label>
        <label class="field">
          <span class="sr-only">Status</span>
          <select class="input" name="status" [ngModel]="query().status ?? ''" (ngModelChange)="update({ status: $event || undefined })">
            <option value="">All statuses</option>
            @for (s of statuses; track s) { <option [value]="s">{{ s }}</option> }
          </select>
        </label>
        <label class="field">
          <span class="field__label">Borrowed from</span>
          <input class="input" type="date" name="from" [(ngModel)]="from" />
        </label>
        <label class="field">
          <span class="field__label">to</span>
          <input class="input" type="date" name="to" [(ngModel)]="to" />
        </label>
      </div>
      <div class="filters__actions">
        <button type="submit" class="btn btn--sm">Apply</button>
        @if (query().userId || query().bookId) {
          <span class="chip">
            Filtered by {{ query().userId ? 'member #' + query().userId : 'book #' + query().bookId }}
            <button type="button" aria-label="Remove filter" (click)="update({ userId: undefined, bookId: undefined })">×</button>
          </span>
        }
      </div>
    </form>

    @if (error()) {
      <div class="alert alert--error" role="alert">{{ error() }}</div>
    }

    <section class="card" [attr.aria-busy]="loading()">
      @if (result(); as page) {
        @if (page.items.length === 0) {
          <div class="empty"><p><strong>No transactions match these filters.</strong></p></div>
        } @else {
          <div class="table-wrap" [class.is-loading]="loading()">
            <app-loan-table [loans]="page.items" [showBorrower]="true" returnLabel="Process return"
                            [busyId]="busyId()" (returnLoan)="returnLoan($event)" />
          </div>
          <app-pagination [page]="page.page" [pageSize]="page.pageSize" [totalCount]="page.totalCount"
                          [totalPages]="page.totalPages" (pageChange)="update({ page: $event })" />
        }
      } @else if (loading()) {
        <div class="skeleton"></div><div class="skeleton"></div>
      }
    </section>
  `,
})
export class AdminLoansPage extends LoanListBase implements OnInit {
  private readonly route = inject(ActivatedRoute);
  protected readonly statuses: LoanState[] = ['Borrowed', 'Overdue', 'Returned'];
  protected search = '';
  protected from = '';
  protected to = '';

  ngOnInit(): void {
    const p = this.route.snapshot.queryParamMap;
    const num = (k: string) => (p.get(k) ? Number(p.get(k)) : undefined);
    this.update({ userId: num('userId'), bookId: num('bookId'), status: (p.get('status') as LoanState) || undefined });
  }

  protected fetch(query: LoanQuery): Observable<PagedResult<Loan>> {
    return this.loansApi.search(query);
  }
}
