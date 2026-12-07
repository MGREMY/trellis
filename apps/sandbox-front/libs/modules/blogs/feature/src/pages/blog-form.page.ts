import { blogsErrorHandler } from '../blogs.error-handler';

import { ApiErrorHandler, hasErrorCode } from '@mgremy/core';
import { MgLoader } from '@mgremy/ng-primitives-extended/loader';
import { MgButton } from '@mgremy/ng-primitives/button';
import { MgError, MgFormField, MgLabel } from '@mgremy/ng-primitives/form-field';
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
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { BlogsApi } from '@sandbox/blogs/data-access';
import { BLOG_NAME_MAX_LENGTH, BlogsErrors } from '@sandbox/blogs/model';
import { ApiError, AppToast } from '@sandbox/platform';
import { finalize } from 'rxjs';

/** Creates a blog, or edits the one of the route */
@Component({
  selector: 'app-blog-form-page',
  imports: [
    MgButton,
    MgError,
    MgFormField,
    MgInput,
    MgLabel,
    MgLoader,
    ReactiveFormsModule,
    RouterLink,
    TranslatePipe,
  ],
  templateUrl: './blog-form.page.html',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class BlogFormPage {
  private readonly _blogsApi = inject(BlogsApi);
  private readonly _router = inject(Router);
  private readonly _toast = inject(AppToast);
  private readonly _destroyRef = inject(DestroyRef);
  private readonly _onError = blogsErrorHandler();

  /** Blog to edit, none to create one */
  readonly blogId = input<string>();

  protected readonly maxLength = BLOG_NAME_MAX_LENGTH;
  protected readonly form = inject(NonNullableFormBuilder).group({
    name: ['', [Validators.required, Validators.maxLength(BLOG_NAME_MAX_LENGTH)]],
    description: [''],
  });

  protected readonly blog = rxResource({
    params: () => this.blogId(),
    stream: ({ params }) => this._blogsApi.getById(params, this._onError),
  });
  protected readonly saving = signal(false);
  protected readonly backLink = computed(() => {
    const id = this.blogId();

    return id === undefined ? ['/blogs'] : ['/blogs', id];
  });

  constructor() {
    effect(() => {
      if (!this.blog.hasValue()) return;

      const { name, description } = this.blog.value();
      this.form.reset({ name, description: description ?? '' });
    });
  }

  protected save(): void {
    // mgError shows the errors of the fields that are dirty
    this.form.markAllAsDirty();
    this.form.markAllAsTouched();
    if (this.form.invalid || this.saving()) return;

    const { name, description } = this.form.getRawValue();
    const input = { name, description: description || null };
    const id = this.blogId();

    this.saving.set(true);
    (id === undefined
      ? this._blogsApi.create(input, this._onSaveError)
      : this._blogsApi.update(id, input, this._onSaveError)
    )
      .pipe(
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this._destroyRef)
      )
      .subscribe((blog) => {
        this._toast.success({ text: 'blogs.form.saved', params: { name: blog.name } });
        void this._router.navigate(['/blogs', blog.id]);
      });
  }

  /** The field shows its own error; the others follow the handler of the module */
  private readonly _onSaveError: ApiErrorHandler<ApiError> = (error, response) => {
    if (!hasErrorCode(error, BlogsErrors.NameTaken)) return this._onError(error, response);

    this.form.controls.name.setErrors({ nameTaken: true });
    return 'handled';
  };
}
