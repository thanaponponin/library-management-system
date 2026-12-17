import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { BehaviorSubject, catchError, combineLatest, debounceTime, of, startWith, switchMap, tap } from 'rxjs';
import { toApiError } from '../../core/api/api-error';
import { AdminApi } from '../../core/api/library-api';
import { PagedResult, UserRole, UserSummary } from '../../core/models';
import { Pagination } from '../../shared/pagination';

@Component({
  selector: 'app-members-page',
  imports: [ReactiveFormsModule, RouterLink, Pagination],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="page-header">
      <div>
        <h1>Members</h1>
        <p class="muted">Library users and how many books each currently has.</p>
      </div>
    </div>

    <div class="card filters">
      <div class="filters__row">
        <label class="field filters__search">
          <span class="sr-only">Search</span>
          <input class="input" type="search" [formControl]="search" placeholder="Name, username or email" />
        </label>
        <label class="field">
          <span class="sr-only">Role</span>
          <select class="input" [formControl]="role">
            <option value="">All roles</option>
            <option value="Member">Members</option>
            <option value="Librarian">Librarians</option>
          </select>
        </label>
      </div>
    </div>

    @if (error()) {
      <div class="alert alert--error" role="alert">{{ error() }}</div>
    }

    <section class="card" [attr.aria-busy]="loading()">
      @if (result(); as page) {
        @if (page.items.length === 0) {
          <div class="empty"><p><strong>No users found.</strong></p></div>
        } @else {
          <div class="table-wrap" [class.is-loading]="loading()">
            <table class="table table--responsive">
              <thead>
                <tr><th scope="col">Name</th><th scope="col">Username</th><th scope="col">Email</th><th scope="col">Role</th><th scope="col">On loan</th><th scope="col"></th></tr>
              </thead>
              <tbody>
                @for (u of page.items; track u.id) {
                  <tr>
                    <td data-label="Name"><strong>{{ u.fullName }}</strong></td>
                    <td data-label="Username" class="mono">{{ u.username }}</td>
                    <td data-label="Email">{{ u.email }}</td>
                    <td data-label="Role"><span class="badge badge--{{ u.role === 'Librarian' ? 'accent' : 'neutral' }}">{{ u.role }}</span></td>
                    <td data-label="On loan">{{ u.activeLoans }}</td>
                    <td data-label=""><a class="link" routerLink="/admin/loans" [queryParams]="{ userId: u.id }">History →</a></td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
          <app-pagination [page]="page.page" [pageSize]="page.pageSize" [totalCount]="page.totalCount"
                          [totalPages]="page.totalPages" (pageChange)="page$.next($event)" />
        }
      }
    </section>
  `,
})
export class MembersPage {
  private readonly api = inject(AdminApi);
  protected readonly search = new FormControl('', { nonNullable: true });
  protected readonly role = new FormControl<UserRole | ''>('', { nonNullable: true });
  protected readonly page$ = new BehaviorSubject(1);
  protected readonly result = signal<PagedResult<UserSummary> | null>(null);
  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);

  constructor() {
    const filters$ = combineLatest([
      this.search.valueChanges.pipe(debounceTime(300), startWith('')),
      this.role.valueChanges.pipe(startWith('' as const)),
    ]).pipe(tap(() => this.page$.next(1)));

    combineLatest([filters$, this.page$])
      .pipe(
        debounceTime(0),
        switchMap(([[search, role], page]) => {
          this.loading.set(true);
          return this.api.users({ search: search.trim(), role: role || undefined, page, pageSize: 15 }).pipe(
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
}
