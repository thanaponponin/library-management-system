import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  AuditLog, AuditQuery, Book, BookDetail, BookQuery, BookRequest, Category, Loan, LoanQuery, PagedResult,
  Recommendation, Shelf, UserQuery, UserSummary,
} from '../models';
import { toParams } from './http-params';

/** Typed gateway to the REST API. Components never build URLs themselves. */
@Injectable({ providedIn: 'root' })
export class BooksApi {
  private readonly http = inject(HttpClient);
  private readonly url = `${environment.apiUrl}/books`;

  search(query: BookQuery): Observable<PagedResult<Book>> {
    return this.http.get<PagedResult<Book>>(this.url, { params: toParams(query) });
  }
  get(id: number): Observable<BookDetail> {
    return this.http.get<BookDetail>(`${this.url}/${id}`);
  }
  create(request: BookRequest): Observable<Book> {
    return this.http.post<Book>(this.url, request);
  }
  update(id: number, request: BookRequest): Observable<Book> {
    return this.http.put<Book>(`${this.url}/${id}`, request);
  }
  delete(id: number): Observable<void> {
    return this.http.delete<void>(`${this.url}/${id}`);
  }
  recommendations(take = 6): Observable<Recommendation[]> {
    return this.http.get<Recommendation[]>(`${environment.apiUrl}/recommendations`, { params: { take } });
  }
}

@Injectable({ providedIn: 'root' })
export class LoansApi {
  private readonly http = inject(HttpClient);
  private readonly url = `${environment.apiUrl}/loans`;

  borrow(bookId: number): Observable<Loan> {
    return this.http.post<Loan>(this.url, { bookId });
  }
  assign(bookId: number, userId: number, loanDays?: number | null): Observable<Loan> {
    return this.http.post<Loan>(`${this.url}/assign`, { bookId, userId, loanDays: loanDays ?? null });
  }
  return(loanId: number): Observable<Loan> {
    return this.http.post<Loan>(`${this.url}/${loanId}/return`, null);
  }
  mine(query: LoanQuery): Observable<PagedResult<Loan>> {
    return this.http.get<PagedResult<Loan>>(`${this.url}/me`, { params: toParams(query) });
  }
  search(query: LoanQuery): Observable<PagedResult<Loan>> {
    return this.http.get<PagedResult<Loan>>(this.url, { params: toParams(query) });
  }
}

@Injectable({ providedIn: 'root' })
export class CatalogApi {
  private readonly http = inject(HttpClient);

  categories(): Observable<Category[]> {
    return this.http.get<Category[]>(`${environment.apiUrl}/categories`);
  }
  shelves(): Observable<Shelf[]> {
    return this.http.get<Shelf[]>(`${environment.apiUrl}/shelves`);
  }
  createCategory(name: string, description: string | null): Observable<Category> {
    return this.http.post<Category>(`${environment.apiUrl}/categories`, { name, description });
  }
  createShelf(code: string, location: string, description: string | null): Observable<Shelf> {
    return this.http.post<Shelf>(`${environment.apiUrl}/shelves`, { code, location, description });
  }
}

@Injectable({ providedIn: 'root' })
export class AdminApi {
  private readonly http = inject(HttpClient);

  users(query: UserQuery): Observable<PagedResult<UserSummary>> {
    return this.http.get<PagedResult<UserSummary>>(`${environment.apiUrl}/users`, { params: toParams(query) });
  }
  auditLogs(query: AuditQuery): Observable<PagedResult<AuditLog>> {
    return this.http.get<PagedResult<AuditLog>>(`${environment.apiUrl}/audit-logs`, { params: toParams(query) });
  }
}
