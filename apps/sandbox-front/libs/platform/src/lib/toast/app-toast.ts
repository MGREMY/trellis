import { ToastContext, ToastMessage } from './toast-message';

import { NgpToastManager } from 'ng-primitives/toast';

import { inject, Injectable } from '@angular/core';

/** A text to display */
export interface AppMessage {
  /** Translation key */
  readonly text: string;
  /** Values interpolated into the text */
  readonly params?: Readonly<Record<string, unknown>>;
  /** Page opened by the message, as a URL or as router commands */
  readonly link?: string | string[];
}

/** Shows short messages above the page */
@Injectable({ providedIn: 'root' })
export class AppToast {
  private readonly _manager = inject(NgpToastManager);

  success(message: AppMessage): void {
    this._show({ ...message, variant: 'success' });
  }

  error(message: AppMessage): void {
    this._show({ ...message, variant: 'error' });
  }

  info(message: AppMessage): void {
    this._show({ ...message, variant: 'info' });
  }

  private _show(context: ToastContext): void {
    this._manager.show(ToastMessage, { context, placement: 'bottom-end', duration: 5000 });
  }
}
