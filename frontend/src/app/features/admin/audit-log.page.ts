import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { BehaviorSubject, catchError, combineLatest, of, startWith, switchMap, tap } from 'rxjs';
import { toApiError } from '../../core/api/api-error';
import { AdminApi } from '../../core/api/library-api';
import { AuditLog, PagedResult } from '../../core/models';
import { Pagination } from '../../shared/pagination';

@Component({
  selector: 'app-audit-log-page',
  imports: [DatePipe, ReactiveFormsModule, Pagination],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="page-header">
      <div>
        <h1>Audit log</h1>
        <p class="muted">Every change to books, loans, users and reference data, recorded automatically.</p>
      </div>
      <label class="field">
        <span class="sr-only">Entity type</span>
        <select class="input" [formControl]="entityType">
          <option value="">All entities</option>
          @for (t of entityTypes; track t) { <option [value]="t">{{ t }}</option> }
        </select>
      </label>
    </div>

    @if (error()) {
      <div class="alert alert--error" role="alert">{{ error() }}</div>
    }

    <section class="card" [attr.aria-busy]="loading()">
      @if (result(); as page) {
        <div class="table-wrap" [class.is-loading]="loading()">
          <table class="table table--responsive">
            <thead><tr><th scope="col">When</th><th scope="col">Who</th><th scope="col">Action</th><th scope="col">Entity</th><th scope="col">Changes</th></tr></thead>
            <tbody>
              @for (a of page.items; track a.id) {
                <tr>
                  <td data-label="When">{{ a.timestamp | date: 'medium' }}</td>
                  <td data-label="Who">{{ a.username ?? 'system' }}</td>
                  <td data-label="Action"><span class="badge badge--{{ tone(a.action) }}">{{ a.action }}</span></td>
                  <td data-label="Entity">{{ a.entityType }} <span class="mono">#{{ a.entityId }}</span></td>
                  <td data-label="Changes">
                    @if (a.changes) {
                      <details><summary>View</summary><pre class="code">{{ pretty(a.changes) }}</pre></details>
                    }
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>
        <app-pagination [page]="page.page" [pageSize]="page.pageSize" [totalCount]="page.totalCount"
                        [totalPages]="page.totalPages" (pageChange)="page$.next($event)" />
      }
    </section>
  `,
})
export class AuditLogPage {
  private readonly api = inject(AdminApi);
  protected readonly entityTypes = ['Book', 'Loan', 'User', 'Category', 'Shelf'];
  protected readonly entityType = new FormControl('', { nonNullable: true });
  protected readonly page$ = new BehaviorSubject(1);
  protected readonly result = signal<PagedResult<AuditLog> | null>(null);
  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);

  constructor() {
    combineLatest([this.entityType.valueChanges.pipe(startWith(''), tap(() => this.page$.next(1))), this.page$])
      .pipe(
        switchMap(([entityType, page]) => {
          this.loading.set(true);
          return this.api.auditLogs({ entityType: entityType || undefined, page, pageSize: 20 }).pipe(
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

  protected tone(action: string): string {
    return action === 'Created' ? 'success' : action === 'Deleted' ? 'danger' : 'info';
  }

  protected pretty(json: string): string {
    try {
      return JSON.stringify(JSON.parse(json), null, 2);
    } catch {
      return json;
    }
  }
}
