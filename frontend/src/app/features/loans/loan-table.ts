import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Loan } from '../../core/models';
import { StatusBadge } from '../../shared/status-badge';

/** Transaction table shared by "My loans" and the librarian's transaction history. */
@Component({
  selector: 'app-loan-table',
  imports: [DatePipe, RouterLink, StatusBadge],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <table class="table table--responsive">
      <thead>
        <tr>
          <th scope="col">Book</th>
          @if (showBorrower()) { <th scope="col">Borrower</th> }
          <th scope="col">Borrowed</th>
          <th scope="col">Due</th>
          <th scope="col">Returned</th>
          <th scope="col">Status</th>
          <th scope="col"><span class="sr-only">Actions</span></th>
        </tr>
      </thead>
      <tbody>
        @for (loan of loans(); track loan.id) {
          <tr>
            <td data-label="Book">
              <a class="table__title" [routerLink]="['/books', loan.bookId]">{{ loan.bookTitle }}</a>
              <small class="muted">{{ loan.bookAuthor }}</small>
            </td>
            @if (showBorrower()) {
              <td data-label="Borrower">
                {{ loan.userFullName }}
                <small class="muted">{{ loan.username }}</small>
              </td>
            }
            <td data-label="Borrowed">
              {{ loan.borrowedAt | date: 'mediumDate' }}
              @if (showBorrower() && loan.issuedBy !== loan.userFullName) {
                <small class="muted">by {{ loan.issuedBy }}</small>
              }
            </td>
            <td data-label="Due">{{ loan.dueDate | date: 'mediumDate' }}</td>
            <td data-label="Returned">
              @if (loan.returnedAt) {
                {{ loan.returnedAt | date: 'mediumDate' }}
              } @else {
                <span class="muted">—</span>
              }
            </td>
            <td data-label="Status"><app-status-badge [status]="loan.status" /></td>
            <td data-label="">
              @if (loan.status !== 'Returned') {
                <button type="button" class="btn btn--ghost btn--sm" [disabled]="busyId() === loan.id" (click)="returnLoan.emit(loan)">
                  {{ busyId() === loan.id ? 'Returning…' : returnLabel() }}
                </button>
              }
            </td>
          </tr>
        }
      </tbody>
    </table>
  `,
})
export class LoanTable {
  readonly loans = input.required<Loan[]>();
  readonly showBorrower = input(false);
  readonly returnLabel = input('Return');
  readonly busyId = input<number | null>(null);
  readonly returnLoan = output<Loan>();
}
