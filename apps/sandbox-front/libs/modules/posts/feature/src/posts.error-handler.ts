import { ApiErrorHandler, hasErrorCode } from '@mgremy/core';

import { inject } from '@angular/core';
import { ApiError, AppToast } from '@sandbox/platform';
import { PostsErrors } from '@sandbox/posts/model';

/** Handles the errors of the module. The others go on to the platform. Must run in an injection context */
export function postsErrorHandler(): ApiErrorHandler<ApiError> {
  const toast = inject(AppToast);

  return (error) => {
    if (hasErrorCode(error, PostsErrors.BlogNotFound)) {
      toast.error({ text: 'posts.errors.blog_not_found' });
      return 'handled';
    }

    return undefined;
  };
}
