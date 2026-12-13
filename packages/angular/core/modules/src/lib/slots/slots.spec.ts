import { AppModule } from '../registry/app-module';
import { provideAppModules } from '../registry/provide-app-modules';
import { SearchProvider } from '../search/search-provider';
import { nextTask, startModules, testModule } from '../testing';
import { contribute, SlotContribution } from './contribute';
import { injectSlot, VisibleContribution } from './slots';

import { createAuth, createAuthorization, RequirementOf } from '@mgremy/core/auth';
import { defineSlot } from '@mgremy/core/models';

import { booleanAttribute, input, Type } from '@angular/core';
import { TestBed } from '@angular/core/testing';

const TABS = defineSlot<{ blogId: string }>('blogs.detail.tabs');
const ACTIONS = defineSlot<{ blogId: string }>('blogs.detail.actions');

class Empty {}

const component = () => Promise.resolve(Empty);
const labels = () =>
  TestBed.runInInjectionContext(() => injectSlot(TABS))().map(({ label }) => label);

describe('injectSlot', () => {
  it('gives the contributions of the active modules to the slot, sorted by order', async () => {
    const load = vi.fn(component);

    await startModules({
      modules: [
        testModule('posts', {
          slots: [
            contribute(TABS, { label: 'last', component: load }),
            contribute(TABS, { label: 'second', order: 20, component: load }),
            contribute(ACTIONS, { label: 'action', component: load }),
          ],
        }),
        testModule('stats', {
          slots: [contribute(TABS, { label: 'first', order: 10, component: load })],
        }),
        testModule('off', { slots: [contribute(TABS, { label: 'off', component: load })] }),
        testModule('silent'),
      ],
      enabled: ['posts', 'stats', 'silent'],
    });

    expect(labels()).toEqual(['first', 'second', 'last']);
    await nextTask();
    expect(load).not.toHaveBeenCalled();
  });

  it.each([
    { permissions: [], visible: [] },
    { permissions: ['write'], visible: [] },
    { permissions: ['read'], visible: ['plain', 'relaxed'] },
    { permissions: ['read', 'write'], visible: ['plain', 'strict', 'relaxed'] },
  ])(
    'adds the requirement of the module to theirs ($permissions)',
    async ({ permissions, visible }) => {
      await startModules({
        modules: [
          testModule('posts', {
            requirement: { permissions: 'read' },
            slots: [
              contribute(TABS, { label: 'plain', component }),
              contribute(TABS, {
                label: 'strict',
                requirement: { permissions: 'write' },
                component,
              }),
              contribute(TABS, { label: 'relaxed', requirement: () => true, component }),
            ],
          }),
        ],
        permissions,
      });

      expect(labels()).toEqual(visible);
    }
  );
});

describe('types', () => {
  const load =
    <T>(type: Type<T>) =>
    () =>
      Promise.resolve(type);

  class Matching {
    readonly blogId = input.required<string>();
    readonly compact = input(undefined, { transform: booleanAttribute });
    readonly page = input<number>();
  }
  class Wider {
    readonly blogId = input<string | number>();
  }
  class WrongType {
    readonly blogId = input.required<number>();
  }
  class NotInContext {
    readonly blogId = input.required<string>();
    readonly postId = input.required<string>();
  }

  it('accepts a component whose inputs are filled by the context', () => {
    contribute(TABS, { label: '', component: load(Empty) });
    contribute(TABS, { label: '', component: load(Matching) });
    contribute(TABS, { label: '', component: load(Wider) });
  });

  it('refuses a component whose inputs cannot be filled by the context', () => {
    // @ts-expect-error -- blogId is a string in the context
    contribute(TABS, { label: '', component: load(WrongType) });
    // @ts-expect-error -- postId is not in the context
    contribute(TABS, { label: '', component: load(NotInContext) });
    contribute(defineSlot<{ blogId?: string }>('optional'), {
      label: '',
      // @ts-expect-error -- blogId may be missing from the context
      component: load(Matching),
    });
  });

  it('keeps the context of the slot', () => {
    expectTypeOf(injectSlot<{ blogId: string }>).returns.returns.toEqualTypeOf<
      readonly VisibleContribution<{ blogId: string }>[]
    >();
    expectTypeOf<VisibleContribution<{ blogId: string }>>().not.toExtend<
      VisibleContribution<{ blogId: number }>
    >();
  });

  it('types every requirement of a module by the handlers of the application', () => {
    interface User {
      email: string;
    }
    const auth = createAuth<User>();
    const authorization = createAuthorization(auth);
    type AppRequirement = RequirementOf<typeof authorization>;

    class Provider implements SearchProvider<AppRequirement> {
      readonly label = '';
      readonly requirement = { permissions: ['posts:read'] };
      search = () => [];
    }

    const typed: AppModule<AppRequirement> = {
      id: 'posts',
      requirement: { permissions: 'posts:read' },
      routes: () => Promise.resolve([]),
      nav: [{ label: '', path: '', requirement: (user) => user.email === '' }],
      slots: [
        contribute(TABS, {
          label: '',
          requirement: [{ permissions: ['posts:read'] }],
          component: load(Matching),
        }),
        contribute(TABS, {
          label: '',
          requirement: (user) => {
            expectTypeOf(user).toEqualTypeOf<User>();
            return true;
          },
          component: load(Matching),
        }),
      ],
      search: () => Promise.resolve(Provider),
    };

    authorization.provideAuthorization();
    provideAppModules({ modules: [typed] });
    expectTypeOf<AppModule<AppRequirement>>().toExtend<AppModule>();

    const wrong: Partial<AppModule<AppRequirement>> = {
      // @ts-expect-error -- no handler for this key
      requirement: { roles: 'admin' },
      // @ts-expect-error -- no handler for this key
      nav: [{ label: '', requirement: { roles: 'admin' } }],
      slots: [
        contribute(TABS, {
          label: '',
          // @ts-expect-error -- no handler for this key
          requirement: { permissions: 'posts:read', roles: 'admin' },
          component: load(Matching),
        }),
      ],
    };
    expect(wrong).toBeDefined();
    expectTypeOf<SlotContribution>().toExtend<SlotContribution<unknown>>();
  });
});
