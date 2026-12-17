/** Options of the module generator once their defaults are applied: the names read by the templates. */
export interface NormalizedOptions {
  /** Id of the module, the same as on the back: `blog-posts` */
  id: string;
  /** `BlogPosts` */
  idClass: string;
  /** `BLOG_POSTS` */
  idConstant: string;
  /** Application declaring the module */
  app: string;
  /** Selector prefix of the application */
  prefix: string;
  skipFormat: boolean;
}
