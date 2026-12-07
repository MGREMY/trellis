import { NotificationEnvelope } from '@mgremy/core/models';
import { NotificationHandler, RenderedNotification } from '@mgremy/core/modules';

import { Injectable } from '@angular/core';
import * as z from 'zod';

const PostPublishedSchema = z.object({ blogId: z.guid(), title: z.string() });

/** Describes the notifications of the module. `null` for the technical ones */
@Injectable()
export class PostsNotificationHandler implements NotificationHandler {
  render({ type, payload }: NotificationEnvelope): RenderedNotification | null {
    if (type !== 'post-published') return null;

    const { blogId, title } = PostPublishedSchema.parse(payload);

    return { title: 'posts.notif.post_published', params: { title }, link: ['/blogs', blogId] };
  }
}
