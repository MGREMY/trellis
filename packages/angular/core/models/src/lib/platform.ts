import { isoDate } from './iso-date';

import * as z from 'zod';

/** Schema of the session's user, returned by `/bff/user`. Extend it when the BFF returns more. */
export const BffUserSchema = z.object({
  sub: z.string(),
  name: z.string().nullable(),
  email: z.string().nullable(),
  /** Logout URL given by the BFF (it carries the session id) */
  logoutUrl: z.string(),
});

/** The session's user, as returned by `/bff/user`. */
export type BffUser = z.output<typeof BffUserSchema>;

/** Schema of the ids of the modules enabled on the back (`GET /api/modules`), whatever loads them. */
export const ActiveModulesSchema = z.array(z.string());

/** Schema of `/api/roles/me/permissions`: the effective permissions of the user (`blogs:read`). */
export const PermissionsSchema = z.array(z.string());

/** Schema of the fields every user of `/api/users` has. Extend it with those of the application. */
export const UserSchema = z.object({
  id: z.guid(),
  userName: z.string(),
  email: z.string(),
  createdAtUtc: isoDate,
});

/** Base of a user of `/api/users`. */
export type User = z.output<typeof UserSchema>;

/** Schema of the fields every role of `/api/roles` has. Extend it with those of the application. */
export const RoleSchema = z.object({
  id: z.guid(),
  name: z.string(),
  /** A system role cannot be changed or deleted */
  isSystem: z.boolean(),
});

/** Base of a role of `/api/roles`. */
export type Role = z.output<typeof RoleSchema>;

/** Schema of a notification, as pushed in real time or returned by `/api/notifications`. */
export const NotificationEnvelopeSchema = z.object({
  id: z.guid(),
  /** Id of the module that published it */
  module: z.string(),
  /** Kind of notification inside the module, in kebab-case (`post-commented`) */
  type: z.string(),
  /** Data of the notification, whose shape depends on `module` and `type`; never a text to display */
  payload: z.unknown(),
  createdAt: isoDate,
  /** `false` for a technical event: pushed once, never stored */
  persistent: z.boolean(),
});

/** A notification published by a module of the back. */
export type NotificationEnvelope = z.output<typeof NotificationEnvelopeSchema>;
