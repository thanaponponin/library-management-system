import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { AvailabilityStatus, LoanState } from '../core/models';

@Component({
  selector: 'app-status-badge',
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<span class="badge badge--{{ tone() }}">{{ status() }}</span>`,
})
export class StatusBadge {
  readonly status = input.required<AvailabilityStatus | LoanState>();

  protected readonly tone = computed(() => {
    switch (this.status()) {
      case 'Available':
      case 'Returned':
        return 'success';
      case 'Borrowed':
        return 'info';
      default:
        return 'danger'; // Unavailable, Overdue
    }
  });
}
