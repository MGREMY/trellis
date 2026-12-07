import { BreadcrumbResolver } from '@mgremy/core/modules';

import { inject } from '@angular/core';
import { BlogsApi } from '@sandbox/blogs/data-access';
import { map } from 'rxjs';

/** Name of the blog of the page. Silent when it fails: the page tells the user */
export const blogNameBreadcrumb: BreadcrumbResolver = (route) =>
  inject(BlogsApi)
    .getById(route.params['blogId'], () => 'handled')
    .pipe(map((blog) => blog.name));
