/** Options of the module generator once their defaults are applied: the names read by the templates. */
export interface NormalizedOptions {
  /** Id of the module, the same as on the back: `blog-posts` */
  id: string;
  /** `BlogPosts` */
  idClass: string;
  /** `blogPosts` */
  idProperty: string;
  /** `BLOG_POSTS` */
  idConstant: string;
  /** Title shown to the user, to translate: `Blog posts` */
  idTitle: string;
  /** One item, in a file name: `blog-post` */
  entityFile: string;
  /** `BlogPost` */
  entityClass: string;
  /** `blogPost` */
  entityProperty: string;
  /** `BLOG_POST` */
  entityConstant: string;
  /** Application declaring the module */
  app: string;
  /** Selector prefix of the application */
  prefix: string;
  skipFormat: boolean;
}
