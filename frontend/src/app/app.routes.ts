import { Routes } from '@angular/router';
import { authGuard, guestGuard, librarianGuard } from './core/auth/guards';
import { Shell } from './layout/shell';

/** Feature pages are lazy-loaded; guards enforce sign-in and the librarian role on the client too. */
export const routes: Routes = [
  {
    path: 'login',
    canActivate: [guestGuard],
    title: 'Sign in · City Library',
    loadComponent: () => import('./features/auth/login.page').then((m) => m.LoginPage),
  },
  {
    path: 'register',
    canActivate: [guestGuard],
    title: 'Create account · City Library',
    loadComponent: () => import('./features/auth/register.page').then((m) => m.RegisterPage),
  },
  {
    path: '',
    component: Shell,
    canActivate: [authGuard],
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'books' },
      {
        path: 'books',
        title: 'Books · City Library',
        loadComponent: () => import('./features/books/book-list.page').then((m) => m.BookListPage),
      },
      {
        path: 'books/new',
        canActivate: [librarianGuard],
        title: 'Add book · City Library',
        loadComponent: () => import('./features/books/book-form.page').then((m) => m.BookFormPage),
      },
      {
        path: 'books/:id',
        title: 'Book · City Library',
        loadComponent: () => import('./features/books/book-detail.page').then((m) => m.BookDetailPage),
      },
      {
        path: 'books/:id/edit',
        canActivate: [librarianGuard],
        title: 'Edit book · City Library',
        loadComponent: () => import('./features/books/book-form.page').then((m) => m.BookFormPage),
      },
      {
        path: 'my-loans',
        title: 'My loans · City Library',
        loadComponent: () => import('./features/loans/my-loans.page').then((m) => m.MyLoansPage),
      },
      {
        path: 'admin',
        canActivate: [librarianGuard],
        children: [
          {
            path: 'loans',
            title: 'Transactions · City Library',
            loadComponent: () => import('./features/admin/admin-loans.page').then((m) => m.AdminLoansPage),
          },
          {
            path: 'members',
            title: 'Members · City Library',
            loadComponent: () => import('./features/admin/members.page').then((m) => m.MembersPage),
          },
          {
            path: 'catalog',
            title: 'Shelves & categories · City Library',
            loadComponent: () => import('./features/admin/catalog.page').then((m) => m.CatalogPage),
          },
          {
            path: 'audit',
            title: 'Audit log · City Library',
            loadComponent: () => import('./features/admin/audit-log.page').then((m) => m.AuditLogPage),
          },
          { path: '', pathMatch: 'full', redirectTo: 'loans' },
        ],
      },
      {
        path: '**',
        title: 'Not found · City Library',
        loadComponent: () => import('./features/not-found.page').then((m) => m.NotFoundPage),
      },
    ],
  },
];
