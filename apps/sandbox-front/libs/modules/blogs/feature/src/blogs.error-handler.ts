import { ApiErrorHandler, hasErrorCode } from '@mgremy/core';

import { inject } from '@angular/core';
import { BlogsErrors } from '@sandbox/blogs/model';
import { ApiError, AppToast } from '@sandbox/platform';

/** Handles the errors of the module. The others go on to the platform. Must run in an injection context */
export function blogsErrorHandler(): ApiErrorHandler<ApiError> {
  const toast = inject(AppToast);

  return (error) => {
    if (hasErrorCode(error, BlogsErrors.NotFound)) {
      toast.error({ text: 'blogs.errors.not_found' });
      return 'handled';
    }
    if (hasErrorCode(error, BlogsErrors.NameTaken)) {
      toast.error({ text: 'blogs.errors.name_taken' });
      return 'handled';
    }

    return undefined;
  };
}
