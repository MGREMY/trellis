import { APP_MODULES, AppModule } from './app-module';
import { resolveActiveModules } from './resolve-active-modules';

import { AUTH_SERVICE, AUTHORIZATION_SERVICE, Requirement } from '@mgremy/core';
import { ActiveModulesSchema } from '@mgremy/core/models';

import { HttpClient } from '@angular/common/http';
import { computed, effect, inject, Injectable, Signal, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';

/** The modules that are active: in the build, enabled on the back, with everything they require. */
export interface ActiveModules {
  /** Active modules, in the order of their declaration. Empty for an anonymous user */
  readonly modules: Signal<readonly AppModule[]>;

  /**
   * Tells whether a module is active. Reactive: a template or a `computed()` follows it.
   *
   * @param id - Id of the module
   * @returns `true` when the module is active, whether or not the user can access it
   */
  isActive(id: string): boolean;

  /**
   * Waits for the active modules. Only useful after a login that stays on the page: otherwise they are loaded before the
   * application starts.
   *
   * @returns A promise rejected when the list cannot be loaded
   */
  whenReady(): Promise<void>;
}

/** Knows which modules are active, and which ones the user can access. */
@Injectable()
export class ModuleRegistry implements ActiveModules {
  private readonly _http = inject(HttpClient);
  private readonly _auth = inject(AUTH_SERVICE, { optional: true });
  private readonly _authorization = inject(AUTHORIZATION_SERVICE, { optional: true });

  // The list is only given to a signed-in user: a new session starts without it, and a late answer goes to the session
  // that asked for it
  private readonly _session = computed(() => {
    this._auth?.isAuthenticated();

    return {
      modules: signal<readonly AppModule[]>([]),
      loading: undefined as Promise<void> | undefined,
    };
  });

  private _misconfigurationLogged = false;

  /** Modules of the build, active or not */
  readonly declared = inject(APP_MODULES, { optional: true }) ?? [];

  readonly modules = computed(() => this._session().modules());

  /** Active modules whose requirement is met by the user */
  readonly accessible = computed(() =>
    this.modules().filter((module) => this.isAuthorized(module.requirement))
  );

  constructor() {
    const ids = this.declared.map((module) => module.id);
    const duplicates = ids.filter((id, index) => ids.indexOf(id) !== index);

    if (duplicates.length > 0) {
      throw new Error(`Modules: several modules have the same id (${duplicates.join(', ')})`);
    }

    // A computed is lazy: without a reader, it would miss a logout followed by the login of someone else
    effect(() => void this._session());
  }

  /** @inheritdoc */
  isActive(id: string): boolean {
    return this.modules().some((module) => module.id === id);
  }

  /** @inheritdoc */
  async whenReady(): Promise<void> {
    await this._auth?.whenReady();

    if (this._auth && !this._auth.isAuthenticated()) return;

    const session = this._session();

    session.loading ??= this._load().then((modules) => session.modules.set(modules));

    await session.loading;
  }

  /** Waits for everything `accessible` depends on */
  async whenAccessReady(): Promise<void> {
    await Promise.all([this.whenReady(), this._authorization?.whenReady()]);
  }

  /** Tells whether the user meets a requirement; having none is always met. Reactive */
  isAuthorized(requirement: Requirement | undefined): boolean {
    if (requirement === undefined) return true;
    if (this._authorization) return this._authorization.isAuthorized(requirement);

    if (!this._misconfigurationLogged) {
      this._misconfigurationLogged = true;
      console.error(
        'Modules: a module has a requirement but provideAuthorization() is missing, access is denied'
      );
    }

    return false;
  }

  private async _load(): Promise<readonly AppModule[]> {
    const enabled = ActiveModulesSchema.parse(
      await firstValueFrom(this._http.get<unknown>('/api/modules'))
    );
    const declared = new Set(this.declared.map((module) => module.id));
    const unknown = enabled.filter((id) => !declared.has(id));

    if (unknown.length > 0) {
      console.warn(`Modules: enabled on the back but not in this build (${unknown.join(', ')})`);
    }

    return resolveActiveModules(this.declared, new Set(enabled));
  }
}
