import { provideConfig } from './config';
import { NOTIFICATION_STREAM } from './notification-stream';

import { TestBed } from '@angular/core/testing';

const hub = vi.hoisted(() => ({
  url: '',
  start: vi.fn<() => Promise<void>>(),
  stop: vi.fn(async () => undefined),
  push: (_message: unknown): void => undefined,
  close: (): void => undefined,
}));

vi.mock('@microsoft/signalr', () => ({
  HttpTransportType: { WebSockets: 1 },
  LogLevel: { None: 6 },
  HubConnectionBuilder: class {
    withUrl(url: string) {
      hub.url = url;
      return this;
    }
    configureLogging() {
      return this;
    }
    build() {
      return {
        start: hub.start,
        stop: hub.stop,
        on: (_name: string, push: typeof hub.push) => (hub.push = push),
        onclose: (close: typeof hub.close) => (hub.close = close),
      };
    }
  },
}));

describe('NOTIFICATION_STREAM', () => {
  const connected = vi.fn();
  const received = vi.fn();

  function connect() {
    TestBed.configureTestingModule({
      providers: [provideConfig({ apiUrl: '/api', defaultLanguage: 'en-US', fakeBack: false })],
    });
    const stream = TestBed.inject(NOTIFICATION_STREAM);
    stream.connected.subscribe(connected);

    return stream.messages.subscribe(received);
  }

  beforeEach(() => {
    vi.useFakeTimers();
    vi.clearAllMocks();
    hub.start.mockReset().mockResolvedValue();
  });

  afterEach(() => vi.useRealTimers());

  it('gives the notifications of the hub', async () => {
    connect();
    await vi.waitFor(() => expect(connected).toHaveBeenCalledOnce());

    hub.push({ id: '1' });

    expect(hub.url).toBe('/api/notifications/hub');
    expect(received).toHaveBeenCalledWith({ id: '1' });
  });

  it('tries again when the first connection fails', async () => {
    hub.start.mockRejectedValueOnce(new Error('offline'));
    connect();
    await vi.waitFor(() => expect(hub.start).toHaveBeenCalledOnce());
    expect(connected).not.toHaveBeenCalled();

    await vi.advanceTimersByTimeAsync(1000);

    expect(hub.start).toHaveBeenCalledTimes(2);
    expect(connected).toHaveBeenCalledOnce();
  });

  it('connects again when the connection closes, and says it', async () => {
    connect();
    await vi.waitFor(() => expect(connected).toHaveBeenCalledOnce());

    hub.close();
    await vi.advanceTimersByTimeAsync(1000);

    expect(connected).toHaveBeenCalledTimes(2);
  });

  it('waits longer each time the connection closes at once', async () => {
    connect();
    await vi.waitFor(() => expect(connected).toHaveBeenCalledOnce());

    hub.close();
    await vi.advanceTimersByTimeAsync(1000);
    hub.close();
    await vi.advanceTimersByTimeAsync(1000);
    expect(hub.start).toHaveBeenCalledTimes(2);

    await vi.advanceTimersByTimeAsync(1000);
    expect(hub.start).toHaveBeenCalledTimes(3);
  });

  it('stops with its subscriber', async () => {
    const subscription = connect();
    await vi.waitFor(() => expect(connected).toHaveBeenCalledOnce());

    subscription.unsubscribe();
    hub.close();
    await vi.advanceTimersByTimeAsync(60_000);

    expect(hub.stop).toHaveBeenCalledOnce();
    expect(hub.start).toHaveBeenCalledOnce();
  });
});
