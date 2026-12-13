import { NotificationEnvelope } from '@mgremy/core/models';

/** What the shell displays for a notification. */
export interface RenderedNotification {
  /** Translation key */
  readonly title: string;
  /** Values interpolated into the title */
  readonly params?: Record<string, string>;
  /** Page opened by the notification, as a URL or as router commands */
  readonly link?: string | string[];
}

/**
 * Handles the notifications of a module. Loaded at the first one, then kept for the session, with the `providers` of
 * its module.
 *
 * @example
  @Injectable()
  export class RolesNotificationHandler implements NotificationHandler {
    render(notification: NotificationEnvelope) {
      return notification.type === 'role-assigned' ? { title: 'roles.assigned', link: '/roles' } : null;
    }
  }
 */
export interface NotificationHandler {
  /**
   * Describes a notification.
   *
   * @param notification - A new notification, or one of the stored list
   * @returns What to display, `null` for nothing (technical event)
   */
  render(notification: NotificationEnvelope): RenderedNotification | null;

  /**
   * Reacts to a new notification, whatever the current page (badge, local cache).
   *
   * @param notification - The notification that has just been received
   */
  onReceive?(notification: NotificationEnvelope): void;
}
