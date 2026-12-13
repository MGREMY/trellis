import { MaybeAsync, toPromise } from '@mgremy/core/utils';

import { Location } from '@angular/common';
import { computed, inject, InjectionToken, Signal, signal } from '@angular/core';

/** Who the user is, and how they sign in and out. */
export interface IAuthService<TUser> {
  /** The signed-in user, `undefined` when anonymous */
  readonly user: Signal<TUser | undefined>;
  /** Whether a user is signed in */
  readonly isAuthenticated: Signal<boolean>;

  /**
   * Waits for the first load of the user. The user is loaded once, whatever the number of calls.
   *
   * @returns A promise rejected when the user cannot be loaded
   */
  whenReady(): Promise<void>;

  /**
   * Loads the user again. With a BFF, this also renews the CSRF cookie.
   *
   * @returns A promise rejected when the user cannot be loaded; the current user is then kept
   */
  init(): Promise<void>;

  /**
   * Signs the user in.
   *
   * @param routerUrl - Route of the application to come back to, the current page by default
   * @returns A promise that never settles when the login leaves the page
   */
  login(routerUrl?: string): Promise<void>;

  /**
   * Signs the user out. Does nothing when anonymous.
   *
   * @returns A promise that never settles when the logout leaves the page
   */
  logout(): Promise<void>;

  /** Forgets the user without signing them out (the session has expired, for instance) */
  clear(): void;
}

/**
 * Injection token of the authentication service, for generic code. An application uses the `injectAuth` of its
 * `createAuth()`, which knows the type of the user.
 */
// eslint-disable-next-line @typescript-eslint/no-explicit-any -- only the application knows the type of its user
export const AUTH_SERVICE = new InjectionToken<IAuthService<any>>('AUTH_SERVICE');

/** How the authentication service talks to what holds the session. `bffClient()` is the one of a BFF. */
export interface AuthClient {
  /**
   * Loads the user of the session.
   *
   * @returns The user, `undefined` or `null` when there is no session
   */
  loadUser(): MaybeAsync<unknown>;

  /**
   * Signs the user in. The user is loaded again once it is done.
   *
   * @param returnUrl - Where to come back to, base href included
   */
  login(returnUrl: string): MaybeAsync<void>;

  /** Signs the user out */
  logout(): MaybeAsync<void>;
}

/** Default `IAuthService`, on top of an `AuthClient`. Created in an injection context. */
export class AuthService<TUser> implements IAuthService<TUser> {
  private readonly _location = inject(Location);

  private readonly _user = signal<TUser | undefined>(undefined);
  private _ready: Promise<void> | undefined;

  readonly user = this._user.asReadonly();
  readonly isAuthenticated = computed(() => this._user() !== undefined);

  constructor(
    private readonly _client: AuthClient,
    private readonly _parse: ((user: unknown) => TUser) | undefined
  ) {}

  /** @inheritdoc */
  whenReady(): Promise<void> {
    return (this._ready ??= this.init());
  }

  /** @inheritdoc */
  async init(): Promise<void> {
    const user = (await toPromise(this._client.loadUser())) ?? undefined;

    this._user.set(user !== undefined && this._parse ? this._parse(user) : (user as TUser));
  }

  /** @inheritdoc */
  async login(routerUrl = this._location.path(true)): Promise<void> {
    await toPromise(this._client.login(this._location.prepareExternalUrl(routerUrl)));
    // Only reached by a client that stays on the page (a popup): the session is new
    await this.init();
  }

  /** @inheritdoc */
  async logout(): Promise<void> {
    if (!this.isAuthenticated()) return;

    await toPromise(this._client.logout());
    this.clear();
  }

  /** @inheritdoc */
  clear(): void {
    this._user.set(undefined);
  }
}
