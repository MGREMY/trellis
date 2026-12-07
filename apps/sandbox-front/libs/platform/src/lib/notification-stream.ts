import { injectConfig } from './config';

import { InjectionToken } from '@angular/core';
import type { HubConnection } from '@microsoft/signalr';
import { Observable, Subject } from 'rxjs';

const MAX_RETRY_DELAY = 30_000;

/** Notifications pushed in real time */
export interface NotificationStream {
  /** The notifications as received: the shell validates them. Connected while it is subscribed. */
  readonly messages: Observable<unknown>;
  /** Emits at each connection. What was sent before is not in `messages`: the stored list has it. */
  readonly connected: Observable<void>;
}

/** The hub of the API, by default */
export const NOTIFICATION_STREAM = new InjectionToken<NotificationStream>('NOTIFICATION_STREAM', {
  providedIn: 'root',
  factory: () => createHubStream(`${injectConfig().apiUrl}/notifications/hub`),
});

function createHubStream(url: string): NotificationStream {
  const connected = new Subject<void>();

  const messages = new Observable<unknown>((subscriber) => {
    let connection: HubConnection | undefined;
    let timer: ReturnType<typeof setTimeout> | undefined;
    let failures = 0;
    let openedAt = Infinity;

    const retry = () => {
      if (subscriber.closed) return;

      // A connection closed at once is a failure too, or a refused user would connect every second
      if (Date.now() - openedAt > MAX_RETRY_DELAY) failures = 0;
      openedAt = Infinity;
      timer = setTimeout(() => void start(), Math.min(1000 * 2 ** failures++, MAX_RETRY_DELAY));
    };

    const start = async () => {
      try {
        connection ??= await build();
        if (subscriber.closed) return;

        await connection.start();
        openedAt = Date.now();
        connected.next();
      } catch {
        retry();
      }
    };

    const build = async () => {
      // On demand: the application does not wait for it to start
      const { HttpTransportType, HubConnectionBuilder, LogLevel } =
        await import('@microsoft/signalr');
      const hub = new HubConnectionBuilder()
        // The negotiation is a POST, which would need the CSRF header of the BFF
        .withUrl(url, { skipNegotiation: true, transport: HttpTransportType.WebSockets })
        .configureLogging(LogLevel.None)
        .build();

      hub.on('notification', (message: unknown) => subscriber.next(message));
      // Not the automatic reconnection of SignalR: it does not cover the first connection, and gives up
      hub.onclose(retry);

      return hub;
    };

    void start();

    return () => {
      clearTimeout(timer);
      void connection?.stop();
    };
  });

  return { messages, connected: connected.asObservable() };
}
