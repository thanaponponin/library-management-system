import { describe, expect, it } from 'vitest';
import { isValidIsbn } from './validators';

describe('isValidIsbn', () => {
  it('accepts valid ISBN-13 with or without hyphens', () => {
    expect(isValidIsbn('9780132350884')).toBe(true);
    expect(isValidIsbn('978-0-13-235088-4')).toBe(true);
  });

  it('accepts valid ISBN-10 including an X check digit', () => {
    expect(isValidIsbn('0306406152')).toBe(true);
    expect(isValidIsbn('080442957X')).toBe(true);
  });

  it('rejects a wrong check digit or length', () => {
    expect(isValidIsbn('9780132350885')).toBe(false);
    expect(isValidIsbn('12345')).toBe(false);
  });
});
