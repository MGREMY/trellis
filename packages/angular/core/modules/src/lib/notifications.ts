import { ModuleClassLoader } from './module-class-loader';
import { ModuleRegistry } from './module-registry';
import { NotificationHandler, RenderedNotification } from './notification-handler';

import { NotificationEnvelope } from '@mgremy/core/models';

import { inject } from '@angular/core';

/** Sends the notifications to the handler of their module. */
export interface NotificationDispatcher {
  /**
   * Handles a notification that has just been received: the module reacts to it, then describes it.
   *
   * @param notification - The new notification
   * @returns What to display, `null` for nothing: technical event, module that is inactive, not allowed or without handler,
   *   or failure (logged)
   */
  receive(notification: NotificationEnvelope): Promise<RenderedNotification | null>;

  /**
   * Describes a notification of the stored list, without any reaction of the module.
   *
   * @param notification - The stored notification
   * @returns The same as `receive`
   */
  render(notification: NotificationEnvelope): Promise<RenderedNotification | null>;
}

/**
 * Injects the dispatcher of the notifications, for the shell.
 *
 * @returns The dispatcher
 *
 * @example
  private readonly _dispatcher = injectNotificationDispatcher();

  connection.on('notification', async (message) => {
    const toast = await this._dispatcher.receive(NotificationEnvelopeSchema.parse(message));
  });
 */
export function injectNotificationDispatcher(): NotificationDispatcher {
  const registry = inject(ModuleRegistry);
  const loader = inject(ModuleClassLoader);

  const dispatch = async (
    notification: NotificationEnvelope,
    handle: (handler: NotificationHandler) => RenderedNotification | null
  ) => {
    try {
      await registry.whenAccessReady();

      const module = registry.accessible().find(({ id }) => id === notification.module);

      return module?.notifications ? handle(await loader.get(module.notifications)) : null;
    } catch (error) {
      console.error(`Notifications: the handler of "${notification.module}" has failed`, error);
      return null;
    }
  };

  return {
    receive: (notification) =>
      dispatch(notification, (handler) => {
        handler.onReceive?.(notification);
        return handler.render(notification);
      }),
    render: (notification) => dispatch(notification, (handler) => handler.render(notification)),
  };
}
