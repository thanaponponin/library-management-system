import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';

@Component({
  selector: 'app-pagination',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (totalCount() > 0) {
      <nav class="pagination" aria-label="Pagination">
        <span class="pagination__summary">{{ from() }}–{{ to() }} of {{ totalCount() }}</span>
        <div class="pagination__controls">
          <button type="button" class="btn btn--ghost btn--sm" [disabled]="page() <= 1" (click)="pageChange.emit(page() - 1)">
            ‹ Prev
          </button>
          <span class="pagination__page">Page {{ page() }} / {{ totalPages() }}</span>
          <button type="button" class="btn btn--ghost btn--sm" [disabled]="page() >= totalPages()" (click)="pageChange.emit(page() + 1)">
            Next ›
          </button>
        </div>
      </nav>
    }
  `,
})
export class Pagination {
  readonly page = input.required<number>();
  readonly pageSize = input.required<number>();
  readonly totalCount = input.required<number>();
  readonly totalPages = input.required<number>();
  readonly pageChange = output<number>();

  protected readonly from = computed(() => (this.page() - 1) * this.pageSize() + 1);
  protected readonly to = computed(() => Math.min(this.page() * this.pageSize(), this.totalCount()));
}
