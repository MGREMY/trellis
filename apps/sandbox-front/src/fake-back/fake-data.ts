/** A blog, as stored by the fake server */
export interface FakeBlog {
  id: string;
  name: string;
  description: string | null;
  createdAt: string;
}

/** A post, as stored by the fake server */
export interface FakePost {
  id: string;
  blogId: string;
  title: string;
  publishedAt: string | null;
}

/** A notification, as sent by the API */
export interface FakeNotification {
  id: string;
  module: string;
  type: string;
  payload: unknown;
  createdAt: string;
  persistent: boolean;
}

const TOPICS = ['Angular', 'Gardening', 'Cooking', 'Travel', 'Music', 'Chess', 'Astronomy'];

const guid = (kind: number, index: number) =>
  `${String(kind).padStart(8, '0')}-0000-4000-8000-${String(index).padStart(12, '0')}`;
// With an offset, as .NET writes a DateTimeOffset
const date = (day: number) => `2026-11-${String((day % 28) + 1).padStart(2, '0')}T09:30:00+01:00`;

export const createBlogs = (): FakeBlog[] =>
  Array.from({ length: 45 }, (_, index) => ({
    id: guid(1, index + 1),
    name: `${TOPICS[index % TOPICS.length]} ${index + 1}`,
    description:
      index % 3 === 0 ? null : `Everything about ${TOPICS[index % TOPICS.length].toLowerCase()}`,
    createdAt: date(index),
  }));

export const createPosts = (blogs: readonly FakeBlog[]): FakePost[] =>
  blogs.slice(0, 12).flatMap((blog, blogIndex) =>
    Array.from({ length: 3 }, (_, index) => ({
      id: guid(2, blogIndex * 3 + index + 1),
      blogId: blog.id,
      title: `${blog.name}, part ${index + 1}`,
      publishedAt: index === 2 ? null : date(blogIndex + index),
    }))
  );

export const createNotifications = (
  blogs: readonly FakeBlog[]
): (FakeNotification & { isRead: boolean })[] => [
  {
    id: guid(3, 1),
    module: 'blogs',
    type: 'blog-created',
    payload: { blogId: blogs[0].id, name: blogs[0].name },
    createdAt: date(1),
    persistent: true,
    isRead: true,
  },
  {
    id: guid(3, 2),
    module: 'posts',
    type: 'post-published',
    payload: { blogId: blogs[1].id, title: `${blogs[1].name}, part 1` },
    createdAt: date(2),
    persistent: true,
    isRead: false,
  },
];
