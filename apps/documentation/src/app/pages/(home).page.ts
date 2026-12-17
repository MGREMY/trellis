import { HomeEventForm } from '../components/home/home-event-form';
import { HomeModule } from '../components/home/home-module';
import { HomeSnippet } from '../components/home/home-snippet';

import { THEME_SERVICE } from '@mgremy/core';
import { MgButton } from '@mgremy/ng-primitives/button';
import { MgSwitch, MgSwitchThumb } from '@mgremy/ng-primitives/switch';

import { NgIcon, provideIcons } from '@ng-icons/core';
import { heroCheck, heroClipboard } from '@ng-icons/heroicons/outline';

import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  imports: [
    RouterLink,
    MgButton,
    MgSwitch,
    MgSwitchThumb,
    NgIcon,
    HomeModule,
    HomeSnippet,
    HomeEventForm,
  ],
  template: `
    <main class="mx-auto flex max-w-5xl flex-col gap-24 px-5 pt-16 pb-24 sm:px-8 sm:pt-24">
      <section class="flex flex-col gap-8">
        <div class="flex max-w-3xl flex-col gap-5">
          <h1 class="text-4xl font-semibold tracking-tight text-balance sm:text-6xl">
            A .NET back and an Angular front that fit together
          </h1>
          <p class="max-w-2xl text-lg text-pretty text-ink/70">
            Trellis generates both applications, and the modules inside them. A module has the same
            id on each side: its routes, its permissions and its errors follow. Try another one.
          </p>
        </div>

        <app-home-module />

        <div class="flex flex-wrap gap-2">
          <a
            mgButton
            variant="primary"
            routerLink="/trellis">
            Discover Trellis
          </a>
          <a
            mgButton
            variant="ghost"
            routerLink="/ng-primitives">
            Only need the components?
          </a>
        </div>
      </section>

      <section class="flex flex-col gap-8">
        <div class="flex max-w-2xl flex-col gap-3">
          <h2 class="text-2xl font-semibold tracking-tight sm:text-3xl">
            Two applications, ready to run
          </h2>
          <p class="text-ink/70">
            The templates are opinionated, and made for each other: the gateway of the back serves
            the front and holds the session, so the browser never sees a token.
          </p>
        </div>

        <div class="grid gap-12 md:grid-cols-2">
          <div class="flex min-w-0 flex-col gap-4">
            <h3 class="text-lg font-semibold">The back</h3>
            <pre
              class="overflow-x-auto rounded-lg bg-surface px-4 py-3 font-mono text-xs ring-1 ring-line sm:text-sm"><code><span class="block">dotnet new install MGremy.Templates</span><span class="block">dotnet new mgremy-app -n MyWiki</span></code></pre>
            <ul class="flex list-disc flex-col gap-1.5 pl-5 text-sm text-ink/70 marker:text-ink/30">
              <li>An API made of modules, a Worker and a database migrator</li>
              <li>A gateway with the login, through OpenID Connect</li>
              <li>Users, roles and notifications already written</li>
              <li>Everything started by one command, with Aspire</li>
            </ul>
            <a
              class="text-sm font-medium underline underline-offset-4"
              routerLink="/trellis/back/application/create">
              Create the back
            </a>
          </div>
          <div class="flex min-w-0 flex-col gap-4">
            <h3 class="text-lg font-semibold">The front</h3>
            <pre
              class="overflow-x-auto rounded-lg bg-surface px-4 py-3 font-mono text-xs ring-1 ring-line sm:text-sm"><code><span class="block">npx create-nx-workspace --preset=&#64;mgremy/plugin</span><span class="block">nx g &#64;mgremy/plugin:app</span></code></pre>
            <ul class="flex list-disc flex-col gap-1.5 pl-5 text-sm text-ink/70 marker:text-ink/30">
              <li>A layout with its navigation, its search and its notifications</li>
              <li>The pages of the users and of the roles</li>
              <li>Translations, and a configuration read at startup</li>
              <li>A Docker image, the GitHub workflows, lint and tests</li>
            </ul>
            <a
              class="text-sm font-medium underline underline-offset-4"
              routerLink="/trellis/front/application/create">
              Create the front
            </a>
          </div>
        </div>
      </section>

      <section class="flex flex-col gap-8">
        <div class="flex max-w-2xl flex-col gap-3">
          <h2 class="text-2xl font-semibold tracking-tight sm:text-3xl">
            The packages behind them
          </h2>
          <p class="text-ink/70">
            The generated code is yours. What every application needs stays in packages, on NuGet
            and on npm, released together with one version.
          </p>
        </div>

        <div class="grid gap-12 md:grid-cols-2">
          <div class="flex min-w-0 flex-col gap-5">
            <div class="flex flex-col gap-2">
              <h3 class="text-lg font-semibold">.NET</h3>
              <p class="text-sm text-ink/70">
                A module only knows the contracts, the host chooses the engines. See
                <a
                  class="font-medium text-ink underline underline-offset-4"
                  routerLink="/trellis/back/packages"
                  >every .NET package</a
                >.
              </p>
            </div>
            <dl class="divide-y divide-line border-y border-line">
              @for (service of dotnetServices; track service.name) {
                <div class="flex flex-col gap-1 py-3">
                  <dt class="flex flex-wrap items-baseline justify-between gap-x-4">
                    <a
                      class="font-medium hover:underline hover:underline-offset-4"
                      [routerLink]="service.path">
                      {{ service.name }}
                    </a>
                    <code class="text-xs text-ink/60">{{ service.provider }}</code>
                  </dt>
                  <dd class="text-sm text-ink/70">{{ service.description }}</dd>
                </div>
              }
            </dl>
          </div>
          <div class="flex min-w-0 flex-col gap-5">
            <div class="flex flex-col gap-2">
              <h3 class="text-lg font-semibold">Angular</h3>
              <p class="text-sm text-ink/70">
                Each service is set up once, in the configuration of the application. See
                <a
                  class="font-medium text-ink underline underline-offset-4"
                  routerLink="/trellis/front/packages"
                  >every Angular package</a
                >.
              </p>
            </div>
            <dl class="divide-y divide-line border-y border-line">
              @for (service of angularServices; track service.name) {
                <div class="flex flex-col gap-1 py-3">
                  <dt class="flex flex-wrap items-baseline justify-between gap-x-4">
                    <a
                      class="font-medium hover:underline hover:underline-offset-4"
                      [routerLink]="service.path">
                      {{ service.name }}
                    </a>
                    <code class="text-xs text-ink/60">{{ service.provider }}</code>
                  </dt>
                  <dd class="text-sm text-ink/70">{{ service.description }}</dd>
                </div>
              }
            </dl>
          </div>
        </div>
      </section>

      <section class="flex flex-col gap-8">
        <div class="flex max-w-3xl flex-col gap-3">
          <h2 class="text-2xl font-semibold tracking-tight text-balance sm:text-3xl">
            Styled components, on your own elements
          </h2>
          <p class="text-pretty text-ink/70">
            Put a directive on a native element: it gets the behavior and the accessibility of
            ng-primitives, and a style you can change. The components work in any Angular
            application, with or without Trellis. Try the values below.
          </p>
        </div>

        <app-home-snippet />

        <div class="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
          <div class="flex items-center gap-2 font-mono text-sm">
            <code class="text-ink/70">{{ install }}</code>
            <button
              mgButton
              variant="ghost"
              size="sm"
              [attr.aria-label]="copied() ? 'Copied' : 'Copy the install command'"
              (click)="copy()">
              <ng-icon [name]="copied() ? 'heroCheck' : 'heroClipboard'" />
            </button>
          </div>
          <div class="flex gap-2">
            <a
              mgButton
              variant="primary"
              routerLink="/ng-primitives">
              Get started
            </a>
            <a
              mgButton
              variant="ghost"
              routerLink="/ng-primitives/components">
              Browse the components
            </a>
          </div>
        </div>
      </section>

      <section class="flex flex-col gap-8">
        <div class="flex max-w-2xl flex-col gap-3">
          <h3 class="text-lg font-semibold">A form, with eight of them</h3>
          <p class="text-ink/70">
            With the signal forms of Angular: the errors show up in their field, the date opens in a
            popover, and creating the event shows a toast.
          </p>
        </div>

        <div class="grid gap-6 lg:grid-cols-[minmax(0,1fr)_16rem]">
          <div
            class="rounded-xl p-6 ring-1 ring-line transition-colors sm:p-10"
            [class.dark]="exampleTheme() === 'dark'"
            [class.light]="exampleTheme() === 'light'"
            [class.bg-surface]="!opposite()"
            [class.bg-page]="opposite()">
            <app-home-event-form [theme]="exampleTheme()" />
          </div>

          <div class="flex flex-col gap-3 text-sm text-ink/70">
            <div class="flex items-center justify-between gap-3 font-medium text-ink">
              <span id="home-opposite-theme">Show it in {{ oppositeTheme() }} mode</span>
              <button
                mgSwitch
                aria-labelledby="home-opposite-theme"
                [mgSwitchChecked]="opposite()"
                (mgSwitchCheckedChange)="opposite.set($event)">
                <span mgSwitchThumb></span>
              </button>
            </div>
            <p>
              The components follow the closest <code class="text-ink">dark</code> or
              <code class="text-ink">light</code> class: a light block can sit in a dark page, and
              the other way around.
            </p>
          </div>
        </div>
      </section>
    </main>

    <footer class="mx-auto max-w-5xl px-5 sm:px-8">
      <div
        class="flex flex-wrap justify-between gap-4 border-t border-line py-8 text-sm text-ink/60">
        <span>Apache License 2.0</span>
        <div class="flex gap-5">
          <a
            class="hover:text-ink"
            href="https://github.com/MGREMY/trellis"
            target="_blank"
            rel="noopener noreferrer">
            GitHub
          </a>
          <a
            class="hover:text-ink"
            href="https://www.npmjs.com/org/mgremy"
            target="_blank"
            rel="noopener noreferrer">
            npm
          </a>
        </div>
      </div>
    </footer>
  `,
  providers: [provideIcons({ heroCheck, heroClipboard })],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export default class HomePage {
  private readonly _themeService = inject(THEME_SERVICE);

  protected readonly install = 'pnpm add @mgremy/ng-primitives @mgremy/styles';
  protected readonly copied = signal(false);
  protected readonly opposite = signal(false);
  protected readonly oppositeTheme = computed(() =>
    this._themeService.theme() === 'dark' ? 'light' : 'dark'
  );
  /** Class of the example: none follows the page, the opposite theme shows the nesting */
  protected readonly exampleTheme = computed(() => (this.opposite() ? this.oppositeTheme() : ''));

  protected readonly dotnetServices = [
    {
      name: 'HTTP',
      provider: 'UseModules()',
      description: 'Routes, versions, permissions, validation and errors of the modules.',
      path: '/trellis/back/packages/http',
    },
    {
      name: 'Messaging',
      provider: 'AddMessaging()',
      description: 'Messages saved with the data, then sent through RabbitMQ.',
      path: '/trellis/back/packages/messaging',
    },
    {
      name: 'Scheduling',
      provider: 'AddScheduling()',
      description: 'Tasks run on a schedule, with Quartz.NET.',
      path: '/trellis/back/packages/scheduling',
    },
    {
      name: 'Caching',
      provider: 'AddCaching()',
      description: 'In memory, shared between the instances through Redis.',
      path: '/trellis/back/packages/caching',
    },
  ];

  protected readonly angularServices = [
    {
      name: 'Configuration',
      provider: 'createConfig()',
      description: 'Values read at startup from assets/config.json, over the build-time ones.',
      path: '/trellis/front/packages/config',
    },
    {
      name: 'Authentication',
      provider: 'createAuth()',
      description: 'Session handled by a BFF: the browser never holds a token.',
      path: '/trellis/front/packages/auth',
    },
    {
      name: 'Theme',
      provider: 'provideTheme()',
      description: 'Light, dark or the system preference, set on the page.',
      path: '/trellis/front/packages/theme',
    },
    {
      name: 'Translation',
      provider: 'provideTranslation()',
      description: 'The current language and the translations of the application.',
      path: '/trellis/front/packages/translation',
    },
  ];

  protected async copy(): Promise<void> {
    await navigator.clipboard.writeText(this.install);
    this.copied.set(true);
    setTimeout(() => this.copied.set(false), 2000);
  }
}
