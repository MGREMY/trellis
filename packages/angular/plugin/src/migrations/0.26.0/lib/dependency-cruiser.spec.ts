import { generated025 } from '../generated-025.testing';
import { updateEnvironmentRule } from './dependency-cruiser';
import { createWorkspace } from './workspace.testing';

const FILE = 'dependency-cruiser.mjs';

describe('updateEnvironmentRule', () => {
  it('lets platform.ts read the environment, instead of app.config.ts', () => {
    const tree = createWorkspace({ [FILE]: generated025[FILE] });

    expect(updateEnvironmentRule(tree)).toBe(true);

    const rules = tree.read(FILE, 'utf-8') ?? '';
    expect(rules).toContain("name: 'only-platform-to-environment'");
    expect(rules).toContain("from: { pathNot: '^apps/[^/]+/src/app/platform\\\\.ts$' }");
    expect(rules).not.toContain('app.config');
    // Nothing else changed
    expect(rules.replace(/only-platform-to-environment[\s\S]*?\},\n {2}\]/, '')).toBe(
      (generated025[FILE] ?? '').replace(/only-app-config-to-environment[\s\S]*?\},\n {2}\]/, '')
    );
  });

  it('changes nothing twice, and when the workspace has no such rule', () => {
    const tree = createWorkspace({ [FILE]: generated025[FILE] });
    updateEnvironmentRule(tree);
    const once = tree.read(FILE, 'utf-8');

    expect(updateEnvironmentRule(tree)).toBe(true);
    expect(tree.read(FILE, 'utf-8')).toBe(once);

    const other = createWorkspace({ [FILE]: 'export default {};\n' });
    expect(updateEnvironmentRule(other)).toBe(true);
    expect(updateEnvironmentRule(createWorkspace())).toBe(true);
  });

  it('reports a rule that is not the generated one, and leaves it', () => {
    const custom = (generated025[FILE] ?? '').replace(
      "severity: 'error',\n      from: { pathNot",
      "severity: 'warn',\n      from: { pathNot"
    );
    const tree = createWorkspace({ [FILE]: custom });

    expect(updateEnvironmentRule(tree)).toBe(false);
    expect(tree.read(FILE, 'utf-8')).toBe(custom);
  });
});
