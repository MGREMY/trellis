import { AppModule } from './app-module';

/**
 * Finds the modules that can run: enabled, with everything they require enabled too, transitively. A required module is
 * never enabled by the one that requires it. The modules of a cycle are logged and left out.
 *
 * @param all - Modules of the build
 * @param enabled - Ids of the modules enabled on the back
 * @returns The active modules, in the order of `all`
 */
export function resolveActiveModules(
  all: readonly AppModule[],
  enabled: ReadonlySet<string>
): AppModule[] {
  const byId = new Map(all.map((module) => [module.id, module]));
  const states = new Map<string, 'visiting' | 'active' | 'inactive'>();

  const visit = (id: string, path: readonly string[]): boolean => {
    const state = states.get(id);

    if (state === 'visiting') {
      console.error(`Modules: cycle of "requires", ${[...path, id].join(' → ')}`);
      return false;
    }
    if (state) return state === 'active';

    const module = byId.get(id);
    if (!module || !enabled.has(id)) {
      states.set(id, 'inactive');
      return false;
    }

    states.set(id, 'visiting');
    const active = (module.requires ?? []).every((required) => visit(required, [...path, id]));
    states.set(id, active ? 'active' : 'inactive');

    return active;
  };

  return all.filter((module) => visit(module.id, []));
}
