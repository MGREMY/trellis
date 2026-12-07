import { ApiErrorHandler, onApiError } from '@mgremy/core';
import { zParse } from '@mgremy/core/utils';

import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Blog, BlogInput, BlogSchema } from '@sandbox/blogs/model';
import {
  ApiError,
  injectConfig,
  PaginationRequest,
  PaginationResponse,
  ZPaginationResponse,
} from '@sandbox/platform';
import { Post, PostSchema } from '@sandbox/posts/model';
import { Observable } from 'rxjs';
import * as z from 'zod';

/** Endpoints of the module. Each call receives the function handling its errors */
@Injectable()
export class BlogsApi {
  private readonly _http = inject(HttpClient);
  private readonly _url = `${injectConfig().apiUrl}/blogs`;

  list(
    request: PaginationRequest<Blog>,
    onError?: ApiErrorHandler<ApiError>
  ): Observable<PaginationResponse<Blog>> {
    return this._http
      .request('QUERY', this._url, { body: request, context: onApiError(onError) })
      .pipe(zParse(ZPaginationResponse(BlogSchema)));
  }

  getById(id: string, onError?: ApiErrorHandler<ApiError>): Observable<Blog> {
    return this._http
      .get(`${this._url}/${id}`, { context: onApiError(onError) })
      .pipe(zParse(BlogSchema));
  }

  /** Only exists when the optional module `posts` is active */
  getPosts(id: string, onError?: ApiErrorHandler<ApiError>): Observable<Post[]> {
    return this._http
      .get(`${this._url}/${id}/posts`, { context: onApiError(onError) })
      .pipe(zParse(z.array(PostSchema)));
  }

  create(blog: BlogInput, onError?: ApiErrorHandler<ApiError>): Observable<Blog> {
    return this._http
      .post(this._url, blog, { context: onApiError(onError) })
      .pipe(zParse(BlogSchema));
  }

  update(id: string, blog: BlogInput, onError?: ApiErrorHandler<ApiError>): Observable<Blog> {
    return this._http
      .put(`${this._url}/${id}`, blog, { context: onApiError(onError) })
      .pipe(zParse(BlogSchema));
  }
}
