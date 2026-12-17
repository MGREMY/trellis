---
name: Notifications
order: 8
---

# Notifications

The back [notifies the user](/trellis/back/module/messages) when a blog is created. It sends a type
and data, never a text: the module `blogs` of the front writes the sentence and gives the link.

## What arrives

The native module `notifications` is connected to the hub of the API. It receives this:

```json
{
  "id": "0199b1a4-0000-7000-8000-000000000000",
  "module": "blogs",
  "type": "blog-created",
  "payload": { "blogId": "0199b1a4-0000-7000-8000-000000000001", "title": "My blog" },
  "createdAt": "2026-12-06T10:00:00+01:00",
  "persistent": true
}
```

`module` tells who can describe it. You have no connection to open, and no list to keep: write the
description, and the notification shows in a toast, then in the bell of the top bar.

## The type and the payload

> libs/modules/blogs/model/src/blogs.notifications.ts

```typescript
import * as z from 'zod';

/** Types of the notifications of the module, the same as on the back */
export const BlogsNotificationTypes = {
  Created: 'blog-created',
} as const;

/** Schema of the payload of `blog-created` */
export const BlogCreatedSchema = z.object({
  blogId: z.guid(),
  title: z.string(),
});
```

> libs/modules/blogs/model/src/index.ts

```typescript
export * from './blog.model';
export * from './blogs.errors';
export * from './blogs.notifications';
export * from './blogs.permissions';
```

## The text and the link

> libs/modules/blogs/feature/src/blogs.notifications.ts

```typescript
import { NotificationEnvelope } from '@mgremy/core/models';
import { NotificationHandler, RenderedNotification } from '@mgremy/core/modules';

import { Injectable } from '@angular/core';
import { BlogCreatedSchema, BlogsNotificationTypes } from '@libs/blogs/model';

/** Gives the notifications of the module their text and their link */
@Injectable()
export default class BlogsNotificationHandler implements NotificationHandler {
  render({ type, payload }: NotificationEnvelope): RenderedNotification | null {
    switch (type) {
      case BlogsNotificationTypes.Created: {
        const { blogId, title } = BlogCreatedSchema.parse(payload);

        return {
          title: 'blogs.notifications.created',
          params: { title },
          link: ['/blogs', blogId],
        };
      }
      default:
        return null;
    }
  }
}
```

- `title` is a translation key, `params` fills it, `link` is the page to open.
- `null` shows nothing. Return it for the types you do not know: the back can be newer than the
  front.
- A payload that does not match the schema is logged in the console, and not shown.

Load it from the descriptor:

> libs/modules/blogs/feature/src/module.ts

```typescript
notifications: () => import('./blogs.notifications'),
```

## The translations

> libs/modules/blogs/feature/src/i18n/en-US.json

```json
"notifications": {
  "created": "Your blog “{{ title }}” is online"
}
```

> libs/modules/blogs/feature/src/i18n/fr-FR.json

```json
"notifications": {
  "created": "Votre blog « {{ title }} » est en ligne"
}
```

## When nothing shows

The notification is ignored when the module is not active, when the user does not have its
`requirement` (`blogs:read`), or when the handler returns `null`.

A handler can also react to a new notification, for instance to update a counter, with
`onReceive()`: see [modules](/trellis/front/packages/modules).

On the back, `Blogs` requires the module `Notifications`. The front needs nothing for this: without
the native module `notifications`, there is no bell, and the handler is never called.
