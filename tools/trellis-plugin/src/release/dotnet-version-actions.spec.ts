import DotnetVersionActions, { findVersionProps } from './dotnet-version-actions';

import type { ProjectGraphProjectNode, Tree } from '@nx/devkit';
import { createTreeWithEmptyWorkspace } from '@nx/devkit/testing';

const PROPS = `<Project>
    <PropertyGroup>
        <TargetFramework>net11.0</TargetFramework>
    </PropertyGroup>
    <PropertyGroup>
        <Version>0.25.0</Version>
        <Authors>MGREMY</Authors>
    </PropertyGroup>
</Project>
`;

const PROJECT_ROOT = 'packages/dotnet/MGremy.Specifications';

function createVersionActions(root = PROJECT_ROOT): DotnetVersionActions {
  const node: ProjectGraphProjectNode = {
    name: 'MGremy.Specifications',
    type: 'lib',
    data: { root },
  };
  type Args = ConstructorParameters<typeof DotnetVersionActions>;
  return new DotnetVersionActions({ name: '__default__' } as Args[0], node, {
    manifestRootsToUpdate: [],
  } as unknown as Args[2]);
}

describe('DotnetVersionActions', () => {
  let tree: Tree;

  beforeEach(() => {
    tree = createTreeWithEmptyWorkspace();
    tree.write('packages/dotnet/Directory.Build.props', PROPS);
    tree.write(
      `${PROJECT_ROOT}/MGremy.Specifications.csproj`,
      '<Project Sdk="Microsoft.NET.Sdk"/>'
    );
  });

  it('reads the current version from the nearest Directory.Build.props', async () => {
    const actions = createVersionActions();
    await actions.init(tree);

    expect(await actions.readCurrentVersionFromSourceManifest(tree)).toEqual({
      currentVersion: '0.25.0',
      manifestPath: 'packages/dotnet/Directory.Build.props',
    });
  });

  it('writes the new version to the <Version> of the props file only', async () => {
    const actions = createVersionActions();
    await actions.init(tree);

    const logs = await actions.updateProjectVersion(tree, '0.26.0');

    expect(tree.read('packages/dotnet/Directory.Build.props', 'utf-8')).toBe(
      PROPS.replace('<Version>0.25.0</Version>', '<Version>0.26.0</Version>')
    );
    expect(logs).toEqual([
      '✍️  New version 0.26.0 written to packages/dotnet/Directory.Build.props',
    ]);
  });

  it('skips a Directory.Build.props without <Version>', async () => {
    tree.write(`${PROJECT_ROOT}/Directory.Build.props`, '<Project><PropertyGroup/></Project>');

    expect(findVersionProps(tree, PROJECT_ROOT)).toEqual({
      path: 'packages/dotnet/Directory.Build.props',
      version: '0.25.0',
    });
  });

  it('prefers the nearest Directory.Build.props with a <Version>', () => {
    tree.write(
      `${PROJECT_ROOT}/Directory.Build.props`,
      '<Project><Version>1.0.0-beta.1</Version></Project>'
    );

    expect(findVersionProps(tree, PROJECT_ROOT)).toEqual({
      path: `${PROJECT_ROOT}/Directory.Build.props`,
      version: '1.0.0-beta.1',
    });
  });

  it('fails validation when no Directory.Build.props holds a <Version>', async () => {
    const actions = createVersionActions('apps/other/Other.Api');
    await actions.init(tree);

    await expect(actions.validate(tree)).rejects.toThrow(
      'The project "MGremy.Specifications" has no Directory.Build.props with a <Version> in apps/other/Other.Api or above it.'
    );
  });

  it('updates no dependency and reads none: project references carry no version', async () => {
    const actions = createVersionActions();

    expect(await actions.updateProjectDependencies()).toEqual([]);
    expect(await actions.readCurrentVersionOfDependency()).toEqual({
      currentVersion: null,
      dependencyCollection: null,
    });
  });

  it('does not resolve a version from a registry', async () => {
    expect(await createVersionActions().readCurrentVersionFromRegistry()).toBeNull();
  });
});
