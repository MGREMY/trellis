import { FakeBackend } from './fake-backend';
import { FakeServer } from './fake-server';

import { HttpBackend } from '@angular/common/http';
import { EnvironmentProviders, inject, makeEnvironmentProviders } from '@angular/core';
import { NOTIFICATION_STREAM } from '@sandbox/platform';
import { NEVER } from 'rxjs';

const ALL_MODULES = ['blogs', 'posts'];
const ALL_PERMISSIONS = ['blogs:read', 'blogs:write', 'posts:read'];

/**
 * Answers `/bff/**` and `/api/**` in memory, for development. To place after `providePlatform()`, whose backend it replaces.
 *
 * @param search - Query of the page: `modules` and `permissions` are comma-separated lists, everything by default and nothing
 *   when empty (`?modules=blogs&permissions=`)
 */
export function provideFakeBack(search = document.location.search): EnvironmentProviders {
  const params = new URLSearchParams(search);
  const list = (name: string, all: string[]) => params.get(name)?.split(',').filter(Boolean) ?? all;

  return makeEnvironmentProviders([
    {
      provide: FakeServer,
      useFactory: () =>
        new FakeServer(list('modules', ALL_MODULES), list('permissions', ALL_PERMISSIONS)),
    },
    { provide: HttpBackend, useClass: FakeBackend },
    {
      provide: NOTIFICATION_STREAM,
      useFactory: () => ({ messages: inject(FakeServer).notifications, connected: NEVER }),
    },
  ]);
}
