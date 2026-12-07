/** What a handler knows besides the user and the value required. */
export interface AuthorizationContext {
  /** Permissions loaded by the `permissions` option of `createAuthorization` */
  readonly permissions: readonly string[];
  /** `mode` of the requirement: whether a list needs all its values or any of them */
  readonly mode: 'all' | 'any';
}

/** Tells whether a user meets the value given to a key of a requirement. */
export type AuthorizationHandler<TUser, TValue> = (
  user: TUser,
  value: TValue,
  context: AuthorizationContext
) => boolean;

/**
 * Creates a handler checking that a list of the user contains the required values: all of them, or any of them with
 * `mode: 'any'`. An empty list of required values is denied.
 *
 * @param select - Reads the list on the user; by default, the permissions loaded by `createAuthorization`
 * @returns The handler, whose value is a string or a list of strings
 *
 * @example
  handlers: { ...defaultHandlers, roles: permissionHandler((user) => user.roles) }
 */
// eslint-disable-next-line @typescript-eslint/no-explicit-any -- without `select`, the handler fits any user
export function permissionHandler<TUser = any>(
  select?: (user: TUser) => readonly string[] | null | undefined
): AuthorizationHandler<TUser, string | readonly string[]> {
  return (user, value, { permissions, mode }) => {
    const owned = (select ? select(user) : permissions) ?? [];
    const required = typeof value === 'string' ? [value] : value;

    if (required.length === 0) return false;

    return mode === 'any'
      ? required.some((item) => owned.includes(item))
      : required.every((item) => owned.includes(item));
  };
}

/** Handlers used by `createAuthorization` when it receives none. Spread them to add yours. */
export const defaultHandlers = { permissions: permissionHandler() };
