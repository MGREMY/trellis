import { AppModule } from '../registry/app-module';
import { nextTask, startModules, testModule } from '../testing';
import { NotificationHandler } from './notification-handler';
import { injectNotificationDispatcher } from './notifications';

import { NotificationEnvelope } from '@mgremy/core/models';

import { inject, Injectable, InjectionToken } from '@angular/core';
import { TestBed } from '@angular/core/testing';

const PREFIX = new InjectionToken<string>('PREFIX', {
  providedIn: 'root',
  factory: () => 'roles',
});

const created = vi.fn();
const received = vi.fn();

@Injectable()
class RolesHandler implements NotificationHandler {
  private readonly _prefix = inject(PREFIX);

  constructor() {
    created();
  }

  render({ type }: NotificationEnvelope) {
    if (type === 'broken') throw new Error('broken');

    return type === 'technical' ? null : { title: `${this._prefix}.${type}`, link: '/roles' };
  }

  onReceive({ type }: NotificationEnvelope) {
    received(type);
  }
}

const notification = (type: string, module = 'roles'): NotificationEnvelope => ({
  id: '0199b1a4-0000-7000-8000-000000000000',
  module,
  type,
  payload: {},
  createdAt: new Date(),
  persistent: true,
});

async function setup(module: Partial<AppModule> = {}, permissions: string[] = []) {
  const load = vi.fn(() => Promise.resolve(RolesHandler));

  await startModules({
    modules: [
      testModule('roles', { notifications: load, ...module }),
      testModule('off', { notifications: load }),
      testModule('silent'),
    ],
    enabled: ['roles', 'silent'],
    permissions,
  });

  return { load, dispatcher: TestBed.runInInjectionContext(injectNotificationDispatcher) };
}

describe('injectNotificationDispatcher', () => {
  let error: ReturnType<typeof vi.spyOn>;

  beforeEach(() => {
    vi.clearAllMocks();
    error = vi.spyOn(console, 'error').mockImplementation(() => undefined);
  });

  afterEach(() => vi.restoreAllMocks());

  it('loads the handler at the first notification and creates it once', async () => {
    const { load, dispatcher } = await setup();

    await nextTask();
    expect(load).not.toHaveBeenCalled();

    const rendered = await Promise.all([
      dispatcher.receive(notification('assigned')),
      dispatcher.receive(notification('removed')),
      TestBed.runInInjectionContext(injectNotificationDispatcher).render(notification('assigned')),
    ]);

    expect(rendered).toEqual([
      { title: 'roles.assigned', link: '/roles' },
      { title: 'roles.removed', link: '/roles' },
      { title: 'roles.assigned', link: '/roles' },
    ]);
    expect(load).toHaveBeenCalledOnce();
    expect(created).toHaveBeenCalledOnce();
  });

  it('lets the module react to a received notification, displayed or not, but not to a stored one', async () => {
    const { dispatcher } = await setup();

    await dispatcher.render(notification('assigned'));
    expect(received).not.toHaveBeenCalled();

    expect(await dispatcher.receive(notification('technical'))).toBeNull();
    expect(received).toHaveBeenCalledExactlyOnceWith('technical');
  });

  it('displays nothing for a module that is inactive, unknown or without handler', async () => {
    const { load, dispatcher } = await setup();

    for (const module of ['off', 'unknown', 'silent']) {
      expect(await dispatcher.receive(notification('assigned', module))).toBeNull();
    }
    expect(load).not.toHaveBeenCalled();
    expect(error).not.toHaveBeenCalled();
  });

  it.each([
    { permissions: [], calls: 0 },
    { permissions: ['roles:read'], calls: 1 },
  ])('applies the requirement of the module ($permissions)', async ({ permissions, calls }) => {
    const { load, dispatcher } = await setup(
      { requirement: { permissions: 'roles:read' } },
      permissions
    );

    await dispatcher.receive(notification('assigned'));

    expect(load).toHaveBeenCalledTimes(calls);
    expect(received).toHaveBeenCalledTimes(calls);
  });

  it('logs a failed load and tries again at the next notification', async () => {
    const load = vi
      .fn(() => Promise.resolve(RolesHandler))
      .mockRejectedValueOnce(new Error('offline'));
    const { dispatcher } = await setup({ notifications: load });

    expect(await dispatcher.receive(notification('assigned'))).toBeNull();
    expect(error).toHaveBeenCalledOnce();

    expect(await dispatcher.receive(notification('assigned'))).not.toBeNull();
    expect(load).toHaveBeenCalledTimes(2);
    expect(created).toHaveBeenCalledOnce();
  });

  it('logs a handler that throws and displays nothing', async () => {
    const { dispatcher } = await setup();

    expect(await dispatcher.receive(notification('broken'))).toBeNull();
    expect(error).toHaveBeenCalledOnce();
  });
});
