import { type Tree } from '@nx/devkit';

const FILE = 'dependency-cruiser.mjs';

// The rule of the preset of 0.25, as it writes it
const OLD_RULE = `    {
      name: 'only-app-config-to-environment',
      comment: 'Read the configuration through CONFIG_SERVICE, only app.config.ts provides the environment',
      severity: 'error',
      from: { pathNot: '^apps/[^/]+/src/app/app\\\\.config\\\\.ts$' },
      to: { path: '^apps/[^/]+/src/environments/' },
    },`;

const NEW_RULE = `    {
      name: 'only-platform-to-environment',
      comment: 'Read the configuration through injectConfig, only platform.ts reads the environment',
      severity: 'error',
      from: { pathNot: '^apps/[^/]+/src/app/platform\\\\.ts$' },
      to: { path: '^apps/[^/]+/src/environments/' },
    },`;

/**
 * Lets `platform.ts` read the environment in the rule of the dependency-cruiser of the preset, which only let
 * `app.config.ts` do it. A rule that is not the generated one is reported by the return value.
 *
 * @param tree - The workspace
 * @returns `false` when the file has a rule of that name that is not the generated one, `true` otherwise
 */
export function updateEnvironmentRule(tree: Tree): boolean {
  const content = tree.read(FILE, 'utf-8');
  if (content === null || !content.includes('only-app-config-to-environment')) return true;

  if (!content.includes(OLD_RULE)) return false;

  tree.write(
    FILE,
    content.replace(OLD_RULE, () => NEW_RULE)
  );
  return true;
}
