import { ChangeDetectionStrategy, Component, OnInit, computed } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Observable } from 'rxjs';
import { Loan, LoanQuery, LoanState, PagedResult } from '../../core/models';
import { Pagination } from '../../shared/pagination';
import { LoanListBase } from './loan-list.base';
import { LoanTable } from './loan-table';

@Component({
  selector: 'app-my-loans-page',
  imports: [RouterLink, LoanTable, Pagination],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="page-header">
      <div>
        <h1>My loans</h1>
        <p class="muted">Books you have borrowed and your full borrowing history.</p>
      </div>
    </div>

    <div class="tabs" role="tablist" aria-label="Filter by status">
      @for (tab of tabs; track tab.label) {
        <button type="button" role="tab" class="tab" [class.tab--active]="query().status === tab.status"
                [attr.aria-selected]="query().status === tab.status" (click)="update({ status: tab.status })">
          {{ tab.label }}
        </button>
      }
    </div>

    @if (error()) {
      <div class="alert alert--error" role="alert">{{ error() }}</div>
    }

    <section class="card" [attr.aria-busy]="loading()">
      @if (result(); as page) {
        @if (page.items.length === 0) {
          <div class="empty">
            <p><strong>{{ emptyText() }}</strong></p>
            <a routerLink="/books" class="btn btn--sm">Browse books</a>
          </div>
        } @else {
          <div class="table-wrap" [class.is-loading]="loading()">
            <app-loan-table [loans]="page.items" [busyId]="busyId()" (returnLoan)="returnLoan($event)" />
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
export class MyLoansPage extends LoanListBase implements OnInit {
  protected readonly tabs: { label: string; status?: LoanState }[] = [
    { label: 'All' },
    { label: 'On loan', status: 'Borrowed' },
    { label: 'Overdue', status: 'Overdue' },
    { label: 'Returned', status: 'Returned' },
  ];

  protected readonly emptyText = computed(() =>
    this.query().status ? `You have no ${this.query().status!.toLowerCase()} loans.` : 'You have not borrowed any books yet.',
  );

  ngOnInit(): void {
    this.reload();
  }

  protected fetch(query: LoanQuery): Observable<PagedResult<Loan>> {
    return this.loansApi.mine(query);
  }
}
