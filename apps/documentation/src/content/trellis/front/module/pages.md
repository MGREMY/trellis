---
name: Pages
order: 3
---

# Pages

The module gets three pages: the list, one blog, and a form used to create and to edit. Their texts
are translation keys, written in [translations](/trellis/front/module/translations): until then, the
pages show the keys.

## Routes

> libs/modules/blogs/feature/src/blogs.routes.ts

```typescript
import { Routes } from '@angular/router';

/** Routes of the module, under `/blogs` */
const routes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    loadComponent: () => import('./pages/blog-list/blog-list.page'),
  },
  {
    path: 'new',
    loadComponent: () => import('./pages/blog-form/blog-form.page'),
  },
  {
    path: ':blogId',
    children: [
      {
        path: '',
        pathMatch: 'full',
        loadComponent: () => import('./pages/blog-detail/blog-detail.page'),
      },
      {
        path: 'edit',
        loadComponent: () => import('./pages/blog-form/blog-form.page'),
      },
    ],
  },
];

export default routes;
```

- The paths are under `/blogs`: `new` is `/blogs/new`.
- `new` comes before `:blogId`, which would match it too.
- Each page is loaded on demand. Its class is the default export of its file, so the `import()`
  needs nothing more.

## The components

The pages use these components:

| Component                                                                   | Used for                                                 |
| --------------------------------------------------------------------------- | -------------------------------------------------------- |
| [`mgButton`](/ng-primitives/components/button)                              | Buttons, and links that look like one                    |
| [`mgTable`](/ng-primitives/components/table)                                | The list                                                 |
| [`mgDialog`](/ng-primitives/components/dialog)                              | The confirmation of the deletion                         |
| [`mgFormField`, `mgLabel`, `mgError`](/ng-primitives/components/form-field) | A field, its label and its errors                        |
| [`mgInput`](/ng-primitives/components/input)                                | A text field                                             |
| [`mgFormControl`](/ng-primitives/components/form-field)                     | Any other native control, here a `<textarea>`            |
| [`mg-loader`](/ng-primitives/components/loader)                             | What is shown while loading                              |
| `app-pager`, `appSortHeader`                                                | The pages and the sorts of a list, from `@libs/platform` |

`app` is the prefix of the application: yours is different if you created it with `--prefix`. The
other classes of the templates are the ones of [Tailwind](https://tailwindcss.com).

## The list

> libs/modules/blogs/feature/src/pages/blog-list/blog-list.page.ts

```typescript
import { LocalizedDatePipe } from '@mgremy/core/pipes';
import { MgLoader } from '@mgremy/ng-primitives-extended/loader';
import { MgTable, MgTableBody, MgTableHeader } from '@mgremy/ng-primitives-extended/table';
import { MgButton } from '@mgremy/ng-primitives/button';

import { TranslatePipe } from '@ngx-translate/core';

import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { BlogsApi } from '@libs/blogs/data-access';
import { apiPaginated, Pager, SortHeader } from '@libs/platform';

/** The blogs, one page at a time */
@Component({
  selector: 'app-blog-list-page',
  imports: [
    LocalizedDatePipe,
    MgButton,
    MgLoader,
    MgTable,
    MgTableBody,
    MgTableHeader,
    Pager,
    RouterLink,
    SortHeader,
    TranslatePipe,
  ],
  templateUrl: './blog-list.page.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export default class BlogListPage {
  private readonly _blogsApi = inject(BlogsApi);

  protected readonly blogs = apiPaginated((request) => this._blogsApi.get(request));

  // mgTable does not accept a readonly array
  protected readonly rows = computed(() => [...this.blogs.items()]);
}
```

> libs/modules/blogs/feature/src/pages/blog-list/blog-list.page.html

```angular-html
<div class="mb-4 flex items-center justify-between gap-2">
  <h1 class="text-2xl font-semibold">{{ 'blogs.list.title' | translate }}</h1>
  <div class="flex gap-2">
    <a
      mgButton
      variant="primary"
      routerLink="new">
      {{ 'blogs.list.new' | translate }}
    </a>
    <button
      mgButton
      type="button"
      [disabled]="blogs.isLoading()"
      (click)="blogs.reload()">
      {{ 'table.refresh' | translate }}
    </button>
  </div>
</div>

<table
  mgTable
  [tableHeader]="header"
  [tableBody]="body"
  [data]="rows()"
  [attr.aria-busy]="blogs.isLoading()">
  <ng-template #header>
    <tr mgTableHeader>
      <th
        appSortHeader="title"
        [list]="blogs">
        {{ 'blogs.fields.title' | translate }}
      </th>
      <th
        appSortHeader="createdAt"
        [list]="blogs">
        {{ 'blogs.fields.created_at' | translate }}
      </th>
    </tr>
  </ng-template>
  <ng-template
    #body
    let-blog>
    <tr mgTableBody>
      <td>
        <a
          class="underline"
          [routerLink]="['/blogs', blog.id]">
          {{ blog.title }}
        </a>
      </td>
      <td>{{ blog.createdAt | localizedDate }}</td>
    </tr>
  </ng-template>
</table>

@if (blogs.isLoading()) {
  <mg-loader />
} @else if (blogs.error()) {
  <p role="alert">{{ 'table.failed' | translate }}</p>
} @else if (rows().length === 0) {
  <p>{{ 'table.empty' | translate }}</p>
}

<app-pager
  class="mt-4 block"
  [list]="blogs" />
```

- `blogs` is the [paginated list](/trellis/front/module/data). `app-pager` and `appSortHeader` only
  need to receive it: they change its page and its sorts.
- `appSortHeader` takes the name of the property to sort.
- `localizedDate` writes the date in the language of the user.
- The texts `table.*` are the ones of the platform, shared by every list.

## The detail

> libs/modules/blogs/feature/src/pages/blog-detail/blog-detail.page.ts

```typescript
import { LocalizedDatePipe } from '@mgremy/core/pipes';
import { MgLoader } from '@mgremy/ng-primitives-extended/loader';
import { MgButton } from '@mgremy/ng-primitives/button';
import {
  MgDialog,
  MgDialogDescription,
  MgDialogOverlay,
  MgDialogTitle,
  MgDialogTrigger,
} from '@mgremy/ng-primitives/dialog';

import { TranslatePipe } from '@ngx-translate/core';

import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  inject,
  input,
  signal,
} from '@angular/core';
import { rxResource, takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router, RouterLink } from '@angular/router';
import { BlogsApi } from '@libs/blogs/data-access';
import { AppToast } from '@libs/platform';
import { finalize } from 'rxjs';

/** A blog, and its deletion */
@Component({
  selector: 'app-blog-detail-page',
  imports: [
    LocalizedDatePipe,
    MgButton,
    MgDialog,
    MgDialogDescription,
    MgDialogOverlay,
    MgDialogTitle,
    MgDialogTrigger,
    MgLoader,
    RouterLink,
    TranslatePipe,
  ],
  templateUrl: './blog-detail.page.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export default class BlogDetailPage {
  private readonly _blogsApi = inject(BlogsApi);
  private readonly _router = inject(Router);
  private readonly _toast = inject(AppToast);
  private readonly _destroyRef = inject(DestroyRef);

  /** From the route */
  readonly blogId = input.required<string>();

  protected readonly blog = rxResource({
    params: () => this.blogId(),
    stream: ({ params }) => this._blogsApi.getById(params),
  });

  protected readonly deleting = signal(false);

  protected delete(close: () => void): void {
    this.deleting.set(true);
    this._blogsApi
      .delete(this.blogId())
      .pipe(
        finalize(() => {
          this.deleting.set(false);
          close();
        }),
        takeUntilDestroyed(this._destroyRef)
      )
      .subscribe(() => {
        this._toast.success({ text: 'blogs.detail.deleted' });
        void this._router.navigate(['/blogs']);
      });
  }
}
```

> libs/modules/blogs/feature/src/pages/blog-detail/blog-detail.page.html

```angular-html
@if (blog.hasValue()) {
  @let current = blog.value();

  <div class="mb-4 flex items-center justify-between gap-2">
    <h1 class="text-2xl font-semibold">{{ current.title }}</h1>
    <div class="flex gap-2">
      <a
        mgButton
        routerLink="edit">
        {{ 'blogs.detail.edit' | translate }}
      </a>
      <button
        mgButton
        variant="danger"
        type="button"
        [mgDialogTrigger]="confirmDelete">
        {{ 'blogs.detail.delete' | translate }}
      </button>
    </div>
  </div>

  <p class="mb-4 text-sm">{{ current.createdAt | localizedDate: 'longDate' }}</p>
  <p class="whitespace-pre-line">{{ current.content }}</p>

  <ng-template
    #confirmDelete
    let-close="close">
    <div mgDialogOverlay>
      <div mgDialog>
        <h2 mgDialogTitle>
          {{ 'blogs.detail.delete_title' | translate: { title: current.title } }}
        </h2>
        <p mgDialogDescription>{{ 'blogs.detail.delete_text' | translate }}</p>
        <div class="mt-4 flex items-center justify-end gap-2">
          <button
            mgButton
            type="button"
            (click)="close()">
            {{ 'blogs.form.cancel' | translate }}
          </button>
          <button
            mgButton
            variant="danger"
            type="button"
            [disabled]="deleting()"
            (click)="delete(close)">
            {{ 'blogs.detail.delete' | translate }}
          </button>
        </div>
      </div>
    </div>
  </ng-template>
} @else if (blog.isLoading()) {
  <mg-loader />
} @else {
  <p role="alert">{{ 'blogs.errors.not_found' | translate }}</p>
}
```

- `blogId` is an input: it receives the `:blogId` of the route.
- `rxResource` loads the blog, and loads another one when `blogId` changes.
- `blog.value()` can only be read after `blog.hasValue()`: it throws when the loading failed.
- `AppToast` shows a short message above the page. It takes a translation key.

## The form

One page creates and edits: `/blogs/new` has no `blogId`, `/blogs/:blogId/edit` has one.

> libs/modules/blogs/feature/src/pages/blog-form/blog-form.page.ts

```typescript
import { MgLoader } from '@mgremy/ng-primitives-extended/loader';
import { MgButton } from '@mgremy/ng-primitives/button';
import { MgError, MgFormControl, MgFormField, MgLabel } from '@mgremy/ng-primitives/form-field';
import { MgInput } from '@mgremy/ng-primitives/input';

import { TranslatePipe } from '@ngx-translate/core';

import {
  ChangeDetectionStrategy,
  Component,
  computed,
  DestroyRef,
  effect,
  inject,
  input,
  signal,
} from '@angular/core';
import { rxResource, takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { form, FormField, FormRoot, maxLength, required } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import { BlogsApi } from '@libs/blogs/data-access';
import { BLOG_TITLE_MAX_LENGTH, BlogDraft } from '@libs/blogs/model';
import { AppToast } from '@libs/platform';
import { firstValueFrom } from 'rxjs';

/** Creates a blog, or edits the one of the route */
@Component({
  selector: 'app-blog-form-page',
  imports: [
    FormField,
    FormRoot,
    MgButton,
    MgError,
    MgFormControl,
    MgFormField,
    MgInput,
    MgLabel,
    MgLoader,
    RouterLink,
    TranslatePipe,
  ],
  templateUrl: './blog-form.page.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export default class BlogFormPage {
  private readonly _blogsApi = inject(BlogsApi);
  private readonly _router = inject(Router);
  private readonly _toast = inject(AppToast);
  private readonly _destroyRef = inject(DestroyRef);

  /** Blog to edit, none to create one */
  readonly blogId = input<string>();

  protected readonly maxLength = BLOG_TITLE_MAX_LENGTH;
  protected readonly blog = rxResource({
    params: () => this.blogId(),
    stream: ({ params }) => this._blogsApi.getById(params),
  });
  protected readonly blogForm = form(
    signal<BlogDraft>({ title: '', content: '' }),
    (path) => {
      required(path.title);
      maxLength(path.title, BLOG_TITLE_MAX_LENGTH);
    },
    { submission: { action: () => this._save() } }
  );
  protected readonly backLink = computed(() => {
    const id = this.blogId();

    return id === undefined ? ['/blogs'] : ['/blogs', id];
  });

  constructor() {
    effect(() => {
      if (!this.blog.hasValue()) return;

      const { title, content } = this.blog.value();
      this.blogForm().reset({ title, content });
    });
  }

  private async _save(): Promise<void> {
    const draft = this.blogForm().value();
    const blog = this.blog.hasValue() ? this.blog.value() : undefined;

    try {
      const saved = await firstValueFrom(
        (blog === undefined
          ? this._blogsApi.create(draft)
          : this._blogsApi.update(blog.id, draft, blog.version)
        ).pipe(takeUntilDestroyed(this._destroyRef))
      );

      this._toast.success({ text: 'blogs.form.saved', params: { title: saved.title } });
      void this._router.navigate(['/blogs', saved.id]);
    } catch {
      // The platform has already shown the error
    }
  }
}
```

> libs/modules/blogs/feature/src/pages/blog-form/blog-form.page.html

```angular-html
<h1 class="mb-4 text-2xl font-semibold">
  {{ (blogId() === undefined ? 'blogs.form.new_title' : 'blogs.form.edit_title') | translate }}
</h1>

@if (blog.isLoading()) {
  <mg-loader />
} @else if (blog.error()) {
  <p role="alert">{{ 'blogs.errors.not_found' | translate }}</p>
} @else {
  <form
    class="flex max-w-2xl flex-col gap-4"
    novalidate
    [formRoot]="blogForm">
    <div mgFormField>
      <span mgLabel>{{ 'blogs.fields.title' | translate }}</span>
      <input
        mgInput
        [formField]="blogForm.title" />
      <p
        mgError
        mgErrorValidator="required">
        {{ 'validation.required' | translate }}
      </p>
      <p
        mgError
        mgErrorValidator="maxLength">
        {{ 'validation.max_length' | translate: { maxLength } }}
      </p>
    </div>
    <div mgFormField>
      <span mgLabel>{{ 'blogs.fields.content' | translate }}</span>
      <textarea
        mgFormControl
        class="h-64"
        [formField]="blogForm.content"></textarea>
    </div>
    <div class="flex gap-2">
      <button
        mgButton
        variant="primary"
        type="submit"
        [disabled]="blogForm().submitting()">
        {{ 'blogs.form.save' | translate }}
      </button>
      <a
        mgButton
        [routerLink]="backLink()">
        {{ 'blogs.form.cancel' | translate }}
      </a>
    </div>
  </form>
}
```

- It is a signal form of Angular: `form()` takes the values, the rules, and what to do on submit.
  See [forms](/ng-primitives/forms).
- `[formRoot]` sends the form only when it is valid, and `submitting()` is true until `_save` ends.
- `reset()` fills the form once the blog is loaded.
- `mgErrorValidator` is the name of the rule whose message it shows. The message only shows once the
  user has changed the field: saving an empty form sends nothing, and shows no message.
- `blog.version` is the version that was loaded, see [data](/trellis/front/module/data).

## Check it

```bash
pnpm exec nx build mywiki
pnpm exec nx lint blogs-feature
```
