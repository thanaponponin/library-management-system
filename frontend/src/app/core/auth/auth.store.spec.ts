import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { ApiError } from '../api/api-error';
import { AuthResponse } from '../models';
import { AuthStore } from './auth.store';
import { authInterceptor, errorInterceptor } from './interceptors';

const response: AuthResponse = {
  accessToken: 'token-123',
  expiresAt: new Date(Date.now() + 3_600_000).toISOString(),
  user: { id: 1, username: 'librarian', email: 'l@x', fullName: 'Lisa', role: 'Librarian', isActive: true, createdAt: '' },
};

describe('AuthStore and interceptors', () => {
  let http: HttpTestingController;
  let store: AuthStore;

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'login', children: [] }]),
        provideHttpClient(withInterceptors([authInterceptor, errorInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    http = TestBed.inject(HttpTestingController);
    store = TestBed.inject(AuthStore);
  });

  afterEach(() => http.verify());

  it('signs in, exposes the role and attaches the token to API calls', () => {
    store.login({ usernameOrEmail: 'librarian', password: 'x' }).subscribe();
    http.expectOne('/api/v1/auth/login').flush(response);

    expect(store.isAuthenticated()).toBe(true);
    expect(store.isLibrarian()).toBe(true);

    TestBed.inject(HttpClient).get('/api/v1/books').subscribe();
    expect(http.expectOne('/api/v1/books').request.headers.get('Authorization')).toBe('Bearer token-123');
  });

  it('turns problem details into an ApiError with field errors', () => {
    let error: ApiError | undefined;
    TestBed.inject(HttpClient).post('/api/v1/books', {}).subscribe({ error: (e) => (error = e) });
    http.expectOne('/api/v1/books').flush(
      { title: 'Validation', detail: 'Please correct the highlighted fields.', code: 'validation_failed', errors: { isbn: ['Bad ISBN'] } },
      { status: 400, statusText: 'Bad Request' },
    );

    expect(error).toBeInstanceOf(ApiError);
    expect(error!.isValidation).toBe(true);
    expect(error!.fieldErrors['isbn']).toEqual(['Bad ISBN']);
  });

  it('signs out when the API rejects the token', () => {
    store.login({ usernameOrEmail: 'librarian', password: 'x' }).subscribe();
    http.expectOne('/api/v1/auth/login').flush(response);

    TestBed.inject(HttpClient).get('/api/v1/loans/me').subscribe({ error: () => undefined });
    http.expectOne('/api/v1/loans/me').flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(store.isAuthenticated()).toBe(false);
  });
});

