import { isoDate } from '@mgremy/core/models';

import * as z from 'zod';

/** Schema of a blog returned by the API */
export const BlogSchema = z.object({
  id: z.guid(),
  name: z.string(),
  description: z.string().nullable(),
  createdAt: isoDate,
  /** Comes from the optional module `posts`: absent when it is not active */
  postCount: z.number().optional(),
});

/** A blog */
export type Blog = z.output<typeof BlogSchema>;

/** What a user can change in a blog */
export type BlogInput = Pick<Blog, 'name' | 'description'>;

/** Longest name accepted by the API */
export const BLOG_NAME_MAX_LENGTH = 50;
