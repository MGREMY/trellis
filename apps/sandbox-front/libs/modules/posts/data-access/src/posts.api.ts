import { ApiErrorHandler, onApiError } from '@mgremy/core';
import { zParse } from '@mgremy/core/utils';

import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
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
export class PostsApi {
  private readonly _http = inject(HttpClient);
  private readonly _url = `${injectConfig().apiUrl}/posts`;

  list(
    request: PaginationRequest<Post>,
    onError?: ApiErrorHandler<ApiError>
  ): Observable<PaginationResponse<Post>> {
    return this._http
      .request('QUERY', this._url, { body: request, context: onApiError(onError) })
      .pipe(zParse(ZPaginationResponse(PostSchema)));
  }

  listByBlog(blogId: string, onError?: ApiErrorHandler<ApiError>): Observable<Post[]> {
    return this._http
      .get(this._url, { params: { blogId }, context: onApiError(onError) })
      .pipe(zParse(z.array(PostSchema)));
  }
}
