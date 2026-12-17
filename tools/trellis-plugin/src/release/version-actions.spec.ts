import DotnetVersionActions from './dotnet-version-actions';
import TrellisVersionActions, { afterAllProjectsVersioned } from './version-actions';

import type { ProjectGraphProjectNode } from '@nx/devkit';
import JsVersionActions, {
  afterAllProjectsVersioned as jsAfterAllProjectsVersioned,
} from '@nx/js/src/release/version-actions';

type Args = ConstructorParameters<typeof TrellisVersionActions>;

function createVersionActions(tags: string[]): unknown {
  const node: ProjectGraphProjectNode = {
    name: 'project',
    type: 'lib',
    data: { root: 'packages/project', tags },
  };
  return new TrellisVersionActions({ name: '__default__' } as Args[0], node, {
    manifestRootsToUpdate: [],
  } as unknown as Args[2]);
}

describe('TrellisVersionActions', () => {
  it('gives the .NET version actions to a project tagged dotnet', () => {
    expect(createVersionActions(['dotnet', 'scope:dotnet'])).toBeInstanceOf(DotnetVersionActions);
  });

  it('gives the JavaScript version actions to any other project', () => {
    expect(createVersionActions(['core'])).toBeInstanceOf(JsVersionActions);
  });

  it('updates the lock file like the JavaScript version actions', () => {
    expect(afterAllProjectsVersioned).toBe(jsAfterAllProjectsVersioned);
  });
});
