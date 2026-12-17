---
name: Errors
order: 4
---

# Errors

The API answers with a code, and the front writes the sentence. The platform already knows the codes
that every module shares; a module adds its own.

## What happens without any code

A request that fails shows a toast, even when the page does nothing. Its text comes from
`libs/platform`:

| Error                                                                 | Text                                 |
| --------------------------------------------------------------------- | ------------------------------------ |
| A code of the platform (`concurrency_conflict`, `validation_failed`…) | The text of this code                |
| A code of a module (`blogs.title_taken`)                              | A general text, chosen by the status |
| The server cannot be reached                                          | “The server cannot be reached”       |
| 401                                                                   | None: the user goes to the login     |

So a title already taken gives “The current state does not allow this”. This page replaces it with a
real explanation.

## The codes

Copy them from `BlogsErrors`, on the [back](/trellis/back/module/services).

> libs/modules/blogs/model/src/blogs.errors.ts

```typescript
/** Error codes of the module, the same as on the back */
export const BlogsErrors = {
  NotFound: 'blogs.not_found',
  TitleTaken: 'blogs.title_taken',
} as const;
```

> libs/modules/blogs/model/src/index.ts

```typescript
export * from './blog.model';
export * from './blogs.errors';
export * from './blogs.permissions';
```

## The handler

> libs/modules/blogs/feature/src/blogs.error-handler.ts

```typescript
import { ApiErrorHandler, hasErrorCode } from '@mgremy/core';

import { inject } from '@angular/core';
import { BlogsErrors } from '@libs/blogs/model';
import { ApiError, ApiProblem, AppToast } from '@libs/platform';

/** Message of each error code of the module */
const MESSAGES: Readonly<Record<string, string>> = {
  [BlogsErrors.NotFound]: 'blogs.errors.not_found',
  [BlogsErrors.TitleTaken]: 'blogs.errors.title_taken',
};

/** Tells the user about the errors of the module. The others go on to the platform */
export function blogsErrorHandler(): ApiErrorHandler<ApiError> {
  const toast = inject(AppToast);

  return (error) => {
    const code = Object.keys(MESSAGES).find((known) => hasErrorCode(error, known));
    if (code === undefined) return undefined;

    const { params } = error as ApiProblem;
    toast.error({ text: MESSAGES[code], params: params ?? undefined });
    return 'handled';
  };
}
```

- It returns `'handled'` when it has told the user, and nothing to let the platform do it.
- `params` are the parameters of the error, such as the `title` already taken. The text can show
  them.

The texts go in the [translations](/trellis/front/module/translations) of the module:

```json
"errors": {
  "not_found": "This blog does not exist",
  "title_taken": "Another blog is already named “{{ title }}”"
}
```

## Use it in a page

Create the handler in the page, and give it to each call:

> libs/modules/blogs/feature/src/pages/blog-list/blog-list.page.ts

```typescript
import { blogsErrorHandler } from '../../blogs.error-handler';
```

```typescript
private readonly _onError = blogsErrorHandler();

protected readonly blogs = apiPaginated((request) => this._blogsApi.get(request, this._onError));
```

Do the same in the detail, for `getById` and `delete`:

> libs/modules/blogs/feature/src/pages/blog-detail/blog-detail.page.ts

```typescript
stream: ({ params }) => this._blogsApi.getById(params, this._onError),
```

```typescript
.delete(this.blogId(), this._onError)
```

## Show an error on its field

In the form, a title already taken belongs under the title, not in a toast. `_save` receives the
form, and returns the errors to show on it:

> libs/modules/blogs/feature/src/pages/blog-form/blog-form.page.ts

```typescript
{
  submission: {
    action: (field) => this._save(field);
  }
}
```

```typescript
/** Sends the form. A title already taken is shown on its field */
private async _save(field: FieldTree<BlogDraft>): Promise<TreeValidationResult> {
  const draft = field().value();
  const blog = this.blog.hasValue() ? this.blog.value() : undefined;
  let refused: TreeValidationResult;
  const onError: ApiErrorHandler<ApiError> = (error, response) => {
    if (!hasErrorCode(error, BlogsErrors.TitleTaken)) return this._onError(error, response);

    refused = { kind: 'titleTaken', fieldTree: field.title };
    return 'handled';
  };

  try {
    const saved = await firstValueFrom(
      (blog === undefined
        ? this._blogsApi.create(draft, onError)
        : this._blogsApi.update(blog.id, draft, blog.version, onError)
      ).pipe(takeUntilDestroyed(this._destroyRef))
    );

    this._toast.success({ text: 'blogs.form.saved', params: { title: saved.title } });
    void this._router.navigate(['/blogs', saved.id]);
    return undefined;
  } catch {
    // The other errors are already shown, by the module or the platform
    return refused;
  }
}
```

The new imports, and the handler for the other errors:

```typescript
import { blogsErrorHandler } from '../../blogs.error-handler';

import { ApiErrorHandler, hasErrorCode } from '@mgremy/core';

import {
  FieldTree,
  form,
  FormField,
  FormRoot,
  maxLength,
  required,
  TreeValidationResult,
} from '@angular/forms/signals';
import { BLOG_TITLE_MAX_LENGTH, BlogDraft, BlogsErrors } from '@libs/blogs/model';
import { ApiError, AppToast } from '@libs/platform';
```

```typescript
private readonly _onError = blogsErrorHandler();
```

Give it to the loading of the blog too: `this._blogsApi.getById(params, this._onError)`.

The message has the same name as the `kind`:

> libs/modules/blogs/feature/src/pages/blog-form/blog-form.page.html

```angular-html
<p
  mgError
  mgErrorValidator="titleTaken">
  {{ 'blogs.errors.title_taken' | translate: { title: blogForm.title().value() } }}
</p>
```

It goes after the other errors of the title, and disappears when the user changes the title.

## Validation errors

The rules of the back are written again in the form (`required`, `maxLength`), so that the user
knows before sending. When the back refuses a value anyway, it answers `validation_failed`, with the
list of the values:

```json
{
  "status": 400,
  "code": "validation_failed",
  "errors": [{ "pointer": "/title", "code": "max_length", "params": { "maxLength": 200 } }]
}
```

The platform then shows “Some values are invalid”. This is enough when the form has the same rules.
When the back has a rule that the form cannot have, show which field is refused:

> libs/modules/blogs/feature/src/pages/blog-form/blog-form.page.ts

```typescript
import { PlatformErrors } from '@mgremy/core/models';

import { ApiError, ApiProblem, AppToast } from '@libs/platform';
```

```typescript
const onError: ApiErrorHandler<ApiError> = (error, response) => {
  if (hasErrorCode(error, BlogsErrors.TitleTaken)) {
    refused = { kind: 'titleTaken', fieldTree: field.title };
    return 'handled';
  }
  if (hasErrorCode(error, PlatformErrors.ValidationFailed)) {
    refused = (error as ApiProblem).errors?.map(({ pointer }) => ({
      kind: 'refused',
      fieldTree: pointer === '/title' ? field.title : field.content,
    }));
    return 'handled';
  }

  return this._onError(error, response);
};
```

> libs/modules/blogs/feature/src/pages/blog-form/blog-form.page.html

```angular-html
<textarea
  mgFormControl
  class="h-64"
  [formField]="blogForm.content"></textarea>
<p
  mgError
  mgErrorValidator="refused">
  {{ 'errors.invalid' | translate }}
</p>
```

Add the same message to the title. Each error also has its `code` and its `params`, for a more
precise text.

How the errors go from a request to the toast is in [errors](/trellis/front/packages/errors).
