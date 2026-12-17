/** Owned value granting every value, as on the back. */
const WILDCARD = '*';

/** What a handler knows besides the user and the value required. */
export interface AuthorizationContext {
  /** Permissions loaded by the `permissions` option of `createAuthorization` */
  readonly permissions: readonly string[];
}

/** Tells whether a user meets the value given to a key of a requirement. */
export type AuthorizationHandler<TUser, TValue> = (
  user: TUser,
  value: TValue,
  context: AuthorizationContext
) => boolean;

/**
 * Creates a handler checking that a list of the user contains all the required values; a list holding `*` contains
 * every value. An empty list of required values is denied. For any of several values, list several requirements:
 * `[{ permissions: 'a' }, { permissions: 'b' }]`.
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
  return (user, value, { permissions }) => {
    const owned = (select ? select(user) : permissions) ?? [];
    const required = typeof value === 'string' ? [value] : value;

    if (required.length === 0) return false;

    return owned.includes(WILDCARD) || required.every((item) => owned.includes(item));
  };
}

/** Handlers used by `createAuthorization` when it receives none. Spread them to add yours. */
export const defaultHandlers = { permissions: permissionHandler() };
