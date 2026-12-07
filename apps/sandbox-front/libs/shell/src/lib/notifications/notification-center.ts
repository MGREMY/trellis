import { NotificationsApi, StoredNotification } from './notifications.api';

import { NotificationEnvelopeSchema } from '@mgremy/core/models';
import { injectNotificationDispatcher, RenderedNotification } from '@mgremy/core/modules';

import { computed, DestroyRef, inject, Injectable, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AppToast, NOTIFICATION_STREAM } from '@sandbox/platform';

/** A notification of the bell */
export interface BellItem {
  readonly notification: StoredNotification;
  readonly rendered: RenderedNotification;
}

/**
 * The only subscriber of the notifications: the stored ones, then those pushed in real time. The module of each one
 * describes it.
 */
@Injectable()
export class NotificationCenter {
  private readonly _api = inject(NotificationsApi);
  private readonly _stream = inject(NOTIFICATION_STREAM);
  private readonly _dispatcher = injectNotificationDispatcher();
  private readonly _toast = inject(AppToast);
  private readonly _destroyRef = inject(DestroyRef);

  private readonly _items = signal<readonly BellItem[]>([]);
  private readonly _failed = signal(false);

  /** Notifications to show in the bell, the latest first */
  readonly items = this._items.asReadonly();
  readonly unreadCount = computed(
    () => this._items().filter(({ notification }) => !notification.isRead).length
  );
  /** Whether the stored notifications could not be loaded */
  readonly failed = this._failed.asReadonly();

  constructor() {
    this._stream.messages
      .pipe(takeUntilDestroyed(this._destroyRef))
      .subscribe((message) => void this._receive(message));

    this._loadStored();
    // Those sent while the stream was not connected
    this._stream.connected
      .pipe(takeUntilDestroyed(this._destroyRef))
      .subscribe(() => this._loadStored());
  }

  markRead(id: string): void {
    this._api
      .markRead(id)
      .pipe(takeUntilDestroyed(this._destroyRef))
      .subscribe(() =>
        this._items.update((items) =>
          items.map((item) =>
            item.notification.id === id
              ? { ...item, notification: { ...item.notification, isRead: true } }
              : item
          )
        )
      );
  }

  private _loadStored(): void {
    this._api
      .list()
      .pipe(takeUntilDestroyed(this._destroyRef))
      .subscribe({
        next: (notifications) => {
          this._failed.set(false);
          void this._addStored(notifications);
        },
        error: (error: unknown) => {
          this._failed.set(true);
          console.error('The notifications could not be loaded', error);
        },
      });
  }

  private async _addStored(notifications: readonly StoredNotification[]): Promise<void> {
    const items = await Promise.all(
      notifications.map(async (notification) => ({
        notification,
        rendered: await this._dispatcher.render(notification),
      }))
    );

    this._add(items);
  }

  private async _receive(message: unknown): Promise<void> {
    const { data: notification, error } = NotificationEnvelopeSchema.safeParse(message);

    if (!notification) {
      console.error('A notification has an unexpected format', error);
      return;
    }

    const rendered = await this._dispatcher.receive(notification);
    if (!rendered) return;

    this._toast.info({ text: rendered.title, params: rendered.params, link: rendered.link });
    // A technical event is never stored: it would disappear from the bell at the next start
    if (notification.persistent) {
      this._add([{ notification: { ...notification, isRead: false }, rendered }]);
    }
  }

  private _add(
    added: readonly { notification: StoredNotification; rendered: RenderedNotification | null }[]
  ): void {
    this._items.update((items) => {
      // A notification pushed while the list was loading can be in both
      const known = new Set(items.map(({ notification }) => notification.id));
      const visible = added.filter(
        (item): item is BellItem => item.rendered !== null && !known.has(item.notification.id)
      );

      return [...items, ...visible].sort(
        (a, b) => b.notification.createdAt.getTime() - a.notification.createdAt.getTime()
      );
    });
  }
}
