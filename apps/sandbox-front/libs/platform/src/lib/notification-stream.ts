import { InjectionToken } from '@angular/core';
import { NEVER, Observable } from 'rxjs';

/**
 * Notifications pushed in real time, as received: the shell validates them. Silent by default, until the back has its hub.
 */
export const NOTIFICATION_STREAM = new InjectionToken<Observable<unknown>>('NOTIFICATION_STREAM', {
  providedIn: 'root',
  factory: () => NEVER,
});
