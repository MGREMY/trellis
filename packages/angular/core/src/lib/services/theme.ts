import { STORAGE_SERVICE } from './storage';

import { DOCUMENT } from '@angular/common';
import {
  EnvironmentProviders,
  inject,
  Injectable,
  InjectionToken,
  makeEnvironmentProviders,
  provideAppInitializer,
  Signal,
  signal,
  Type,
} from '@angular/core';

/** Key of the theme in the storage service. */
const THEME_STORAGE_KEY = 'theme.current';

/** Injection token of the theme service. */
export const THEME_SERVICE = new InjectionToken<IThemeService>('THEME_SERVICE');

/** Available themes. */
export type Theme = 'light' | 'dark';

/** Light or dark theme of the application. */
export interface IThemeService {
  /** The current theme */
  readonly theme: Signal<Theme>;

  /** Applies the current theme; called by an app initializer, before the first render */
  init(): void;
  /** Returns the theme to use: the stored one, or the system preference */
  getTheme(): Theme;
  /** Applies and stores `value` */
  setTheme(value: Theme): void;
  /** Switches between light and dark */
  toggle(): void;
}

/** Stores the theme and sets the `dark` or `light` class on `<html>` (the latter overrides a dark system preference) */
@Injectable()
export class ThemeService implements IThemeService {
  private readonly _storageService = inject(STORAGE_SERVICE);
  private readonly _document = inject(DOCUMENT);

  private readonly _theme = signal<Theme>(this.getTheme());
  readonly theme = this._theme.asReadonly();

  /** @inheritdoc */
  init(): void {
    this._apply(this._theme());
  }

  /** Stored theme, or the system preference when the user never chose one */
  getTheme(): Theme {
    const storageValue = this._storageService.getItem(THEME_STORAGE_KEY);

    if (storageValue === 'light' || storageValue === 'dark') {
      return storageValue;
    }

    return this._document.defaultView?.matchMedia?.('(prefers-color-scheme: dark)').matches
      ? 'dark'
      : 'light';
  }

  /** @inheritdoc */
  setTheme(value: Theme): void {
    this._storageService.setItem(THEME_STORAGE_KEY, value);
    this._theme.set(value);
    this._apply(value);
  }

  /** @inheritdoc */
  toggle(): void {
    this.setTheme(this._theme() === 'dark' ? 'light' : 'dark');
  }

  private _apply(value: Theme): void {
    this._document.documentElement.classList.toggle('dark', value === 'dark');
    this._document.documentElement.classList.toggle('light', value === 'light');
  }
}

/**
 * Provides the theme service. Requires `provideStorage()`.
 *
 * @param options.service - Custom implementation, `ThemeService` by default
 * @returns The providers
 */
export function provideTheme(options?: { service?: Type<IThemeService> }): EnvironmentProviders {
  return makeEnvironmentProviders([
    { provide: THEME_SERVICE, useClass: options?.service ?? ThemeService },
    provideAppInitializer(() => inject(THEME_SERVICE).init()),
  ]);
}
