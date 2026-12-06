import { Injectable, InjectionToken, Provider, Type } from '@angular/core';

/** Injection token of the storage service. */
export const STORAGE_SERVICE = new InjectionToken<IStorageService>('STORAGE_SERVICE');

/** Persistent key-value storage of strings. */
export interface IStorageService {
  /** Returns the value stored for `key`, `undefined` when there is none */
  getItem(key: string): string | undefined;
  /** Stores `value` for `key` */
  setItem(key: string, value: string): void;
  /** Removes the value stored for `key` */
  removeItem(key: string): void;
  /** Removes every stored value */
  clear(): void;
}

/** Default `IStorageService`, persisted in the browser. */
@Injectable()
export class StorageService implements IStorageService {
  /** @inheritdoc */
  getItem(key: string): string | undefined {
    return localStorage.getItem(key) ?? undefined;
  }

  /** @inheritdoc */
  setItem(key: string, value: string): void {
    localStorage.setItem(key, value);
  }

  /** @inheritdoc */
  removeItem(key: string): void {
    localStorage.removeItem(key);
  }

  /** @inheritdoc */
  clear(): void {
    localStorage.clear();
  }
}

/**
 * Provides the storage service.
 *
 * @param options.service - Custom implementation, `StorageService` by default
 * @returns The providers
 */
export function provideStorageConfig(options?: { service?: Type<IStorageService> }): Provider[] {
  return [{ provide: STORAGE_SERVICE, useClass: options?.service ?? StorageService }];
}
