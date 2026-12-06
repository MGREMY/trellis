import { contribute } from './contribute';
import { SlotOutlet } from './slot-outlet';
import { VisibleContribution } from './slots';
import { deferred, nextTask } from './test-setup';

import { defineSlot } from '@mgremy/core/models';

import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  inject,
  input,
  signal,
  Type,
} from '@angular/core';
import { TestBed } from '@angular/core/testing';

interface Context {
  blogId: string;
  draft?: boolean;
  unused?: number;
}

const TABS = defineSlot<Context>('blogs.detail.tabs');
const created = vi.fn();
const destroyed = vi.fn();

@Component({
  template: 'posts of {{ blogId() }} {{ draft() }} {{ size() }}',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
class Posts {
  readonly blogId = input.required<string>();
  readonly draft = input<boolean | undefined>(true);
  readonly size = input<number | undefined>(10);

  constructor() {
    created();
    inject(DestroyRef).onDestroy(destroyed);
  }
}

@Component({ template: 'stats', changeDetection: ChangeDetectionStrategy.OnPush })
class Stats {}

@Component({
  imports: [SlotOutlet],
  template: `@if (visible()) {
    <ng-container
      [slotOutlet]="tab()"
      [slotOutletContext]="context()" />
  }`,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
class Host {
  readonly visible = signal(true);
  readonly tab = signal<VisibleContribution<Context>>(tab(() => Promise.resolve(Posts)));
  readonly context = signal<Context>({ blogId: '1' });
}

function tab<T>(component: () => Promise<Type<T>>): VisibleContribution<Context> {
  return contribute(TABS, { label: 'tab', component: component as () => Promise<Type<unknown>> });
}

function setup() {
  const fixture = TestBed.createComponent(Host);

  return {
    host: fixture.componentInstance,
    text: async () => {
      await fixture.whenStable();
      await nextTask();
      await fixture.whenStable();
      return fixture.nativeElement.textContent.trim();
    },
  };
}

describe('SlotOutlet', () => {
  beforeEach(() => vi.clearAllMocks());
  afterEach(() => vi.restoreAllMocks());

  it('loads the component when it is rendered, not before', async () => {
    const { host, text } = setup();
    const load = vi.fn(() => Promise.resolve(Stats));
    host.visible.set(false);
    host.tab.set(tab(load));

    expect(await text()).toBe('');
    expect(load).not.toHaveBeenCalled();

    host.visible.set(true);
    expect(await text()).toBe('stats');
    expect(load).toHaveBeenCalledOnce();
  });

  it('gives the context to the inputs having the same names, the others keeping their default value', async () => {
    const { host, text } = setup();
    host.context.set({ blogId: '1', unused: 3 });

    expect(await text()).toBe('posts of 1 true 10');
  });

  it('updates the inputs without creating the component again', async () => {
    const { host, text } = setup();
    await text();

    host.context.set({ blogId: '2', draft: false });
    expect(await text()).toBe('posts of 2 false 10');

    host.context.set({ blogId: '2' });
    expect(await text()).toBe('posts of 2  10');
    expect(created).toHaveBeenCalledOnce();
  });

  it('uses the last context when it changes during the load', async () => {
    const { host, text } = setup();
    const load = deferred<Type<Posts>>();
    host.tab.set(tab(() => load.promise));
    expect(await text()).toBe('');

    host.context.set({ blogId: '2' });
    await text();
    load.resolve(Posts);

    expect(await text()).toBe('posts of 2 true 10');
  });

  it('replaces the component when the contribution changes', async () => {
    const { host, text } = setup();
    await text();

    host.tab.set(tab(() => Promise.resolve(Stats)));

    expect(await text()).toBe('stats');
    expect(destroyed).toHaveBeenCalledOnce();
  });

  it('ignores the late load of the previous contribution', async () => {
    const { host, text } = setup();
    const late = deferred<Type<Posts>>();
    host.tab.set(tab(() => late.promise));
    await text();

    host.tab.set(tab(() => Promise.resolve(Stats)));
    expect(await text()).toBe('stats');

    late.resolve(Posts);
    expect(await text()).toBe('stats');
    expect(created).not.toHaveBeenCalled();
  });

  it('ignores a load that ends after the outlet is destroyed', async () => {
    const error = vi.spyOn(console, 'error').mockImplementation(() => undefined);
    const { host, text } = setup();
    const late = deferred<Type<Posts>>();
    host.tab.set(tab(() => late.promise));
    await text();

    host.visible.set(false);
    await text();
    late.resolve(Posts);

    expect(await text()).toBe('');
    expect(created).not.toHaveBeenCalled();
    expect(error).not.toHaveBeenCalled();
  });

  it('logs a failed load and can show another contribution', async () => {
    const error = vi.spyOn(console, 'error').mockImplementation(() => undefined);
    const { host, text } = setup();
    host.tab.set(tab(() => Promise.reject(new Error('offline'))));

    expect(await text()).toBe('');
    expect(error).toHaveBeenCalledOnce();

    host.tab.set(tab(() => Promise.resolve(Stats)));
    expect(await text()).toBe('stats');
  });
});
