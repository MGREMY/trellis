import { NotificationEnvelope } from '@mgremy/core/models';
import { NotificationHandler, RenderedNotification } from '@mgremy/core/modules';

import { Injectable } from '@angular/core';
import * as z from 'zod';

const BlogCreatedSchema = z.object({ blogId: z.guid(), name: z.string() });

/** Describes the notifications of the module. `null` for the technical ones */
@Injectable()
export class BlogsNotificationHandler implements NotificationHandler {
  render({ type, payload }: NotificationEnvelope): RenderedNotification | null {
    switch (type) {
      case 'blog-created': {
        const { blogId, name } = BlogCreatedSchema.parse(payload);

        return { title: 'blogs.notif.blog_created', params: { name }, link: ['/blogs', blogId] };
      }
      case 'export-ready':
        return { title: 'blogs.notif.export_ready' };
      default:
        return null;
    }
  }
}
