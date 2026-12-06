import { AuthorizationHandler } from './handlers';

/** Handlers by key of the requirements, each with its own type of value. */
export type AuthorizationHandlers<TUser, TValues> = {
  readonly [K in keyof TValues]: AuthorizationHandler<TUser, TValues[K]>;
};

/** Values that must all be met, by key of their handler. */
export type RequirementObject<TValues = Record<string, unknown>> = {
  readonly [K in keyof TValues]?: TValues[K];
} & {
  /** Whether a list needs `all` its values (default) or `any` of them */
  readonly mode?: 'all' | 'any';
};

/**
 * What a user must have: an object whose keys must all be met, a list of objects of which one must be met, or a
 * function. Not typed by default, for generic code: an application uses `RequirementOf`.
 *
 * @example
  { permissions: ['users:read', 'users:write'] }
  [{ permissions: 'users:write' }, { claim: { type: 'team', value: 'ops' } }]
  (user) => user.email === 'jane@example.com'
 */
// eslint-disable-next-line @typescript-eslint/no-explicit-any -- only the application knows the type of its user
export type Requirement<TUser = any, TValues = Record<string, unknown>> =
  | RequirementObject<TValues>
  | readonly RequirementObject<TValues>[]
  | ((user: TUser) => boolean);
