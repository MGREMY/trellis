---
name: Models
order: 7
sourceUrl: 'https://github.com/mgremy/trellis/tree/main/packages/angular/core/models'
---

# Models

**@mgremy/core/models** holds the contracts of the platform, aligned on the backend template
[my-app_back](https://github.com/MGREMY/my-app_back). They are [Zod](https://zod.dev) schemas: the
types are inferred from them, and a response is validated when it is parsed. It depends on nothing
else, so that a module can import it alone.

| Name                           | Description                                                               |
| ------------------------------ | ------------------------------------------------------------------------- |
| **BffUserSchema**              | The session's user, returned by **/bff/user**                             |
| **ZProblemDetails**            | An [RFC 9457](https://www.rfc-editor.org/rfc/rfc9457) problem, extendable |
| **PlatformErrors**             | Error codes shared by every module of the back                            |
| **isoDate**                    | Codec between the ISO 8601 dates of the API and **Date**                  |
| **PermissionsSchema**          | The permissions of the user, such as `blogs:read`                         |
| **ActiveModulesSchema**        | The ids of the modules enabled on the back                                |
| **UserSchema**, **RoleSchema** | The fields every user and role of the API has                             |
| **NotificationEnvelopeSchema** | A notification published by a module                                      |
| **defineSlot**                 | Declares a place of a page where other modules can add something          |

```typescript
export const ZApiProblem = ZProblemDetails.extend({ code: z.string().optional() });

const ZPost = z.object({ publishedAt: isoDate.nullable() });
ZPost.parse({ publishedAt: '2026-12-06T10:00:00+01:00' }); // { publishedAt: Date }
```

Extend the schemas with the fields of your application: **BffUserSchema** to **createAuth({ parse
})**, **ZProblemDetails** to **createErrorHandling**.
