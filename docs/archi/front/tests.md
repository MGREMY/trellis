# Tests

> **Read this when** you write a test, add a test to a new project, or change the test setup or the
> coverage.

## Setup

- [Vitest](https://vitest.dev) in every package, inferred by the `@nx/vitest` plugin (`test` target,
  `run` mode).
- Angular libraries use `@analogjs/vite-plugin-angular` and `@analogjs/vitest-angular`
  (`src/test-setup.ts` calls `setupTestBed()`), with jsdom. There is no host application: never use
  `@angular/build:unit-test`.
- The plugin (`packages/angular/plugin`) and `@mgremy/styles` run plain TypeScript tests.
- Globals are enabled: no import of `describe`, `it`, `expect`.

```bash
pnpm exec nx test ng-primitives
pnpm exec nx test ng-primitives --coverage
pnpm exec nx run-many -t test --all
```

## Writing tests

- The spec sits next to the file it tests: `mg-button/mg-button.spec.ts`. Helpers shared by the
  specs of an entry point go to `src/lib/testing.ts`, never exported.
- `describe` names the class or function, `it` says the expected behaviour in a sentence
  (`it('applies the recipe of its variant and size')`).
- Directives are tested through a host component, with signals to drive the inputs:

```typescript
@Component({
  imports: [MgButton],
  template: `<button
    mgButton
    [variant]="variant()">
    Button
  </button>`,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
class TestHost {
  readonly variant = signal<'default' | 'primary'>('default');
}

it('applies the recipe of its variant', async () => {
  const fixture = TestBed.createComponent(TestHost);
  await fixture.whenStable();
  const button: HTMLElement = fixture.nativeElement.querySelector('button');

  expect(button.getAttribute('data-mg-slot')).toBe('button');
  expect(button.classList).toContain('mg:bg-neutral-100');
});
```

- Wait with `await fixture.whenStable()` (zoneless), never `fixture.detectChanges()` loops.

## What to test

- **Directives**: the slot, the classes of the recipe for the variant and size, the variant
  inherited by the parts, the config provider, the classes of the application kept, the
  `ControlValueAccessor` when there is one.
- **Recipes**: `recipes.spec.ts` checks every exported recipe (only `mg:` classes, a named group);
  add a recipe spec for compound variants or anything the generic one cannot see.
- **Core**: services through their token and a `TestBed` with their providers, HTTP with
  `HttpTestingController`.
- **Plugin**: the generators on a virtual tree (`createTreeWithEmptyWorkspace`).
- **Tools**: `tools/trellis-plugin` runs Vitest in node (`vitest.config.mts`), for instance the .NET
  release version actions on a virtual tree. Workspace tooling: no Cobertura file, not in Codecov.

Test our code, not ng-primitives, Angular or Tailwind. A test asserts the expected behaviour, never
the current one, and is never skipped.

## Coverage

The coverage of each project is configured in its `vite.config.mts`: provider v8, reporters
`text-summary`, `html` and `cobertura`, into `coverage/<project path>/`. Every source file counts,
tested or not (`include: ['**/src/**/*.ts']`, specs, `test-setup.ts`, `testing.ts` and `index.ts`
excluded). The CI uploads the Cobertura files to Codecov
([ci-and-release.md](../common/ci-and-release.md#codecov)).

The .NET tests ([back tests](../back/tests.md)) always collect their coverage with coverlet.MTP: the
`test` target options of the `@nx/dotnet` plugin entry (`nx.json`) add `--coverlet` and
`--results-directory` to `dotnet test`, and `packages/dotnet/tests/testconfig.json` sets the
Cobertura format and the measured assemblies. Reports land in
`coverage/packages/dotnet/<test project>/coverage.cobertura.<timestamp>.xml` (the timestamp is
coverlet's, delete the folder to drop the old ones). Do not pass `--coverage` to a .NET test target:
`dotnet test` rejects the unknown option.
