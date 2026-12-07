import { onApiError } from '@mgremy/core';
import { NotificationEnvelopeSchema } from '@mgremy/core/models';
import { zParse } from '@mgremy/core/utils';

import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { ApiError, injectConfig } from '@sandbox/platform';
import { Observable } from 'rxjs';
import * as z from 'zod';

/** Schema of a notification of the stored list */
export const StoredNotificationSchema = NotificationEnvelopeSchema.extend({ isRead: z.boolean() });

/** A notification of the stored list */
export type StoredNotification = z.output<typeof StoredNotificationSchema>;

@Injectable()
export class NotificationsApi {
  private readonly _http = inject(HttpClient);
  private readonly _url = `${injectConfig().apiUrl}/notifications`;

  list(): Observable<StoredNotification[]> {
    return this._http
      .get(this._url, {
        // The bell shows the failure itself
        context: onApiError<ApiError>(() => 'handled'),
      })
      .pipe(zParse(z.array(StoredNotificationSchema)));
  }

  markRead(id: string): Observable<unknown> {
    return this._http.put(`${this._url}/${id}/read`, null);
  }
}
