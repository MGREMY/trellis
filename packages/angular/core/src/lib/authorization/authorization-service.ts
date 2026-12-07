import { IAuthService } from '../auth/auth-service';
import { AuthorizationHandlers, Requirement, RequirementObject } from './requirement';

import { MaybeAsync, toPromise } from '@mgremy/core/utils';

import {
  computed,
  effect,
  inject,
  InjectionToken,
  Injector,
  isDevMode,
  runInInjectionContext,
  Signal,
  signal,
} from '@angular/core';

/** What the user is allowed to do. */
export interface IAuthorizationService<TRequirement = Requirement> {
  /** Permissions of the user, empty when anonymous */
  readonly permissions: Signal<readonly string[]>;
  /** Page shown to a signed-in user who lacks a right */
  readonly forbiddenUrl: string;

  /**
   * Waits for the user and their permissions.
   *
   * @returns A promise rejected when the user or the permissions cannot be loaded
   */
  whenReady(): Promise<void>;

  /**
   * Tells whether the user meets a requirement. Reactive: a template or a `computed()` follows the user and their
   * permissions. Whatever cannot be checked is denied.
   *
   * @param requirement - What the user must have
   * @returns `true` when the requirement is met, always `false` for an anonymous user
   */
  isAuthorized(requirement: TRequirement): boolean;
}

/**
 * Injection token of the authorization service, for generic code. An application uses the `injectAuthorization` of its
 * `createAuthorization()`, which knows its requirements.
 */
export const AUTHORIZATION_SERVICE = new InjectionToken<IAuthorizationService>(
  'AUTHORIZATION_SERVICE'
);

/** Default `IAuthorizationService`. Created in an injection context. */
export class AuthorizationService<TUser> implements IAuthorizationService {
  private readonly _injector = inject(Injector);

  // Permissions belong to one session: a new one starts empty, and a late answer goes to the session that asked for it
  private readonly _session = computed(() => {
    this._auth.isAuthenticated();

    return {
      permissions: signal<readonly string[]>([]),
      loading: undefined as Promise<void> | undefined,
    };
  });

  readonly permissions = computed(() => this._session().permissions());

  constructor(
    private readonly _auth: IAuthService<TUser>,
    // eslint-disable-next-line @typescript-eslint/no-explicit-any -- each handler has its own type of value
    private readonly _handlers: AuthorizationHandlers<TUser, Record<string, any>>,
    private readonly _loadPermissions: (() => MaybeAsync<readonly string[]>) | undefined,
    readonly forbiddenUrl: string
  ) {
    // A computed is lazy: without a reader, it would miss a logout followed by the login of someone else
    effect(() => void this._session());
  }

  /** @inheritdoc */
  async whenReady(): Promise<void> {
    await this._auth.whenReady();

    if (!this._auth.isAuthenticated() || !this._loadPermissions) return;

    const session = this._session();
    const load = this._loadPermissions;

    session.loading ??= toPromise(runInInjectionContext(this._injector, load)).then((permissions) =>
      session.permissions.set(permissions)
    );

    await session.loading;
  }

  /** @inheritdoc */
  isAuthorized(requirement: Requirement<TUser>): boolean {
    const user = this._auth.user();

    if (user === undefined) return false;

    if (typeof requirement === 'function') return this._passes(() => requirement(user));

    if (!isList(requirement)) return this._meetsAll(user, requirement);

    if (requirement.length === 0) logMisuse('an empty list of requirements is always denied');

    return requirement.some((item) => this._meetsAll(user, item));
  }

  private _meetsAll(user: TUser, requirement: RequirementObject): boolean {
    const { mode = 'all', ...values } = requirement;
    const entries = Object.entries(values);
    const context = { permissions: this.permissions(), mode };

    if (entries.length === 0) logMisuse('a requirement without any key is always denied');

    return (
      entries.length > 0 &&
      entries.every(([key, value]) => {
        if (!Object.hasOwn(this._handlers, key)) {
          logMisuse(`no handler for the key "${key}", which is always denied`);
          return false;
        }

        if (value === undefined) {
          logMisuse(`the key "${key}" is undefined, which is always denied`);
          return false;
        }

        return this._passes(() => this._handlers[key](user, value, context));
      })
    );
  }

  private _passes(check: () => boolean): boolean {
    try {
      // Strict: a truthy value, such as the promise of an untyped async handler, is not an agreement
      return check() === true;
    } catch (error) {
      console.error('Authorization: denied, the check has thrown', error);
      return false;
    }
  }
}

// `Array.isArray` does not narrow a readonly array
function isList(
  requirement: RequirementObject | readonly RequirementObject[]
): requirement is readonly RequirementObject[] {
  return Array.isArray(requirement);
}

function logMisuse(message: string): void {
  if (isDevMode()) console.error(`Authorization: ${message}`);
}
