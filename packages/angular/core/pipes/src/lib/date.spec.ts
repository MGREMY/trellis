import { LocalizedDatePipe } from './date';

import { CURRENT_LOCALE } from '@mgremy/core';

import { registerLocaleData } from '@angular/common';
import localeFr from '@angular/common/locales/fr';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';

registerLocaleData(localeFr);

describe('LocalizedDatePipe', () => {
  const date = new Date(Date.UTC(2026, 0, 15));

  it('formats with LOCALE_ID without any translation provider', () => {
    const pipe = TestBed.runInInjectionContext(() => new LocalizedDatePipe());

    expect(pipe.transform(date, 'MMMM', 'UTC')).toBe('January');
  });

  it('follows the current locale', () => {
    const locale = signal('en-US');
    TestBed.configureTestingModule({ providers: [{ provide: CURRENT_LOCALE, useValue: locale }] });
    const pipe = TestBed.runInInjectionContext(() => new LocalizedDatePipe());

    expect(pipe.transform(date, 'MMMM', 'UTC')).toBe('January');

    locale.set('fr-FR');

    expect(pipe.transform(date, 'MMMM', 'UTC')).toBe('janvier');
  });

  it('returns null for an empty value', () => {
    const pipe = TestBed.runInInjectionContext(() => new LocalizedDatePipe());

    expect(pipe.transform(null)).toBeNull();
  });
});
