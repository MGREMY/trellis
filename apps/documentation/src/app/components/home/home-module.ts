import { ChangeDetectionStrategy, Component, computed, signal } from '@angular/core';

const MODULES = ['blogs', 'invoices', 'blog-posts'] as const;

/**
 * Hero of the home page: the names a module takes on the back and on the front, side by side. Choosing another module
 * changes them all, which shows the idea of Trellis: one id, the same on both sides.
 */
@Component({
  selector: 'app-home-module',
  template: `
    <div
      class="flex flex-wrap items-center gap-x-4 gap-y-2 border-b border-line px-5 py-4 sm:px-8"
      role="group"
      aria-label="Module shown">
      <span class="text-sm text-ink/70">Module</span>
      @for (module of modules; track module) {
        <button
          class="cursor-pointer rounded-sm px-1.5 py-0.5 font-mono text-sm underline decoration-ink/30 decoration-dotted underline-offset-4 hover:bg-ink/15 focus-visible:outline-2 focus-visible:outline-ink aria-pressed:bg-ink aria-pressed:text-page aria-pressed:no-underline"
          type="button"
          [attr.aria-pressed]="module === id()"
          (click)="id.set(module)">
          {{ module }}
        </button>
      }
    </div>

    <table class="block w-full text-left text-sm md:table md:table-fixed">
      <thead class="hidden md:table-header-group">
        <tr class="border-b border-line">
          <th class="w-32 py-3 pl-8"><span class="sr-only">Name</span></th>
          <th
            class="px-4 py-3 font-semibold"
            scope="col">
            Back, .NET
          </th>
          <th
            class="py-3 pr-8 pl-4 font-semibold"
            scope="col">
            Front, Angular
          </th>
        </tr>
      </thead>
      <tbody class="block divide-y divide-line md:table-row-group">
        @for (row of rows(); track row.name) {
          <tr class="flex flex-col gap-1.5 px-5 py-3 md:table-row md:p-0">
            <th
              class="font-medium text-ink/70 md:py-3 md:pl-8"
              scope="row">
              {{ row.name }}
            </th>
            <td class="md:px-4 md:py-3">
              <span class="mr-2 text-xs text-ink/60 md:hidden">Back</span>
              <code class="text-[0.8125rem] wrap-anywhere">{{ row.back }}</code>
            </td>
            <td class="md:py-3 md:pr-8 md:pl-4">
              <span class="mr-2 text-xs text-ink/60 md:hidden">Front</span>
              <code class="text-[0.8125rem] wrap-anywhere">{{ row.front }}</code>
            </td>
          </tr>
        }
      </tbody>
    </table>
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: { class: 'block overflow-hidden rounded-xl bg-surface ring-1 ring-line' },
})
export class HomeModule {
  protected readonly modules = MODULES;
  protected readonly id = signal<(typeof MODULES)[number]>('blogs');

  protected readonly rows = computed(() => {
    const id = this.id();
    const name = id
      .split('-')
      .map((word) => word[0].toUpperCase() + word.slice(1))
      .join('');

    return [
      {
        name: 'Generate',
        back: `dotnet new mgremy-module -n ${name} --app MyWiki`,
        front: `nx g @mgremy/plugin:module ${id} --app mywiki`,
      },
      { name: 'Code', back: `Src/Modules/${name}`, front: `libs/modules/${id}` },
      { name: 'Address', back: `/api/${id}`, front: `/app/${id}` },
      { name: 'Permission', back: `${id}:write`, front: `${id}:write` },
      { name: 'Error', back: `${id}.not_found`, front: `${id}.errors.not_found` },
    ];
  });
}
