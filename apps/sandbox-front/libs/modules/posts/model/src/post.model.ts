import { isoDate } from '@mgremy/core/models';

import * as z from 'zod';

/** Schema of a post returned by the API */
export const PostSchema = z.object({
  id: z.guid(),
  blogId: z.guid(),
  title: z.string(),
  /** `null` for a draft */
  publishedAt: isoDate.nullable(),
});

/** A post of a blog */
export type Post = z.output<typeof PostSchema>;
