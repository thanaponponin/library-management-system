/** Contracts mirrored from the API (Lms.Application DTOs). Enums are serialized as strings. */

export type UserRole = 'Member' | 'Librarian';
export type AvailabilityStatus = 'Available' | 'Unavailable';
export type LoanState = 'Borrowed' | 'Overdue' | 'Returned';
export type SortDirection = 'Asc' | 'Desc';
export type BookSortField = 'Title' | 'Author' | 'PublicationYear' | 'CreatedAt' | 'Availability';

export interface User {
  id: number;
  username: string;
  email: string;
  fullName: string;
  role: UserRole;
  isActive: boolean;
  createdAt: string;
}

export interface AuthResponse {
  accessToken: string;
  expiresAt: string;
  user: User;
}

export interface LoginRequest {
  usernameOrEmail: string;
  password: string;
}

export interface RegisterRequest {
  username: string;
  email: string;
  fullName: string;
  password: string;
}

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  hasNext: boolean;
  hasPrevious: boolean;
}

export interface Book {
  id: number;
  isbn: string;
  title: string;
  author: string;
  publisher: string;
  publicationYear: number;
  description: string | null;
  categoryId: number;
  categoryName: string;
  shelfId: number;
  shelfCode: string;
  shelfLocation: string;
  totalCopies: number;
  availableCopies: number;
  availabilityStatus: AvailabilityStatus;
  createdAt: string;
  updatedAt: string | null;
}

export interface CurrentBorrower {
  loanId: number;
  userId: number;
  fullName: string;
  username: string;
  borrowedAt: string;
  dueDate: string;
  isOverdue: boolean;
}

export interface BookDetail {
  book: Book;
  borrowedByCurrentUser: boolean;
  currentUserLoanId: number | null;
  currentBorrowers: CurrentBorrower[] | null;
}

export interface BookRequest {
  isbn: string;
  title: string;
  author: string;
  publisher: string;
  publicationYear: number;
  categoryId: number;
  shelfId: number;
  totalCopies: number;
  description: string | null;
}

export interface BookQuery {
  search?: string;
  title?: string;
  author?: string;
  isbn?: string;
  publisher?: string;
  categoryId?: number;
  shelfId?: number;
  status?: AvailabilityStatus;
  yearFrom?: number;
  yearTo?: number;
  sortBy?: BookSortField;
  sortDirection?: SortDirection;
  page?: number;
  pageSize?: number;
}

export interface Loan {
  id: number;
  bookId: number;
  bookTitle: string;
  bookAuthor: string;
  bookIsbn: string;
  userId: number;
  userFullName: string;
  username: string;
  userEmail: string;
  issuedBy: string;
  borrowedAt: string;
  dueDate: string;
  returnedAt: string | null;
  returnProcessedBy: string | null;
  status: LoanState;
}

export interface LoanQuery {
  userId?: number;
  bookId?: number;
  status?: LoanState;
  search?: string;
  borrowedFrom?: string;
  borrowedTo?: string;
  sortDirection?: SortDirection;
  page?: number;
  pageSize?: number;
}

export interface Category {
  id: number;
  name: string;
  description: string | null;
}

export interface Shelf {
  id: number;
  code: string;
  location: string;
  description: string | null;
}

export interface UserSummary {
  id: number;
  username: string;
  email: string;
  fullName: string;
  role: UserRole;
  isActive: boolean;
  activeLoans: number;
}

export interface UserQuery {
  search?: string;
  role?: UserRole;
  page?: number;
  pageSize?: number;
}

export interface Recommendation {
  book: Book;
  score: number;
  reason: string;
}

export interface AuditLog {
  id: number;
  timestamp: string;
  userId: number | null;
  username: string | null;
  action: string;
  entityType: string;
  entityId: string;
  changes: string | null;
}

export interface AuditQuery {
  entityType?: string;
  entityId?: string;
  userId?: number;
  page?: number;
  pageSize?: number;
}
