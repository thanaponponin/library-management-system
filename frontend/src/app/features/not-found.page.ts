import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-not-found-page',
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="card empty">
      <h1>Page not found</h1>
      <p class="muted">The page you were looking for does not exist.</p>
      <a routerLink="/books" class="btn">Go to books</a>
    </div>
  `,
})
export class NotFoundPage {}
