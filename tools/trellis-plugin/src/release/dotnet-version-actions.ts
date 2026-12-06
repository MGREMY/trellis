/**
 * Nx release version actions of the .NET packages.
 *
 * Nx release has no .NET implementation: this one reads and writes the single `<Version>` of the
 * nearest `Directory.Build.props` above the project (packages/dotnet/Directory.Build.props), shared
 * by every .NET package. Wired per project (`release.version.versionActions` in the `project.json`
 * next to each packable `.csproj`), so that the npm and NuGet packages stay in one fixed release
 * group, with one version.
 *
 * Project references carry no version: there is no dependency to update.
 */
import type { Tree } from '@nx/devkit';
import { VersionActions } from 'nx/release';

import { dirname, join } from 'path';

/** Name of the MSBuild file holding the shared `<Version>` of the .NET packages. */
export const DIRECTORY_BUILD_PROPS = 'Directory.Build.props';

const VERSION_ELEMENT = /<Version>\s*([^<\s]+)\s*<\/Version>/;

/**
 * Finds the nearest `Directory.Build.props` holding a `<Version>`, from the project root up to the
 * workspace root, like MSBuild resolves the version of a project.
 *
 * @param tree - The tree to read from.
 * @param projectRoot - The root of the .NET project, relative to the workspace root.
 * @returns The path of the props file and its version, or `null` when there is none.
 */
export function findVersionProps(
  tree: Tree,
  projectRoot: string
): { path: string; version: string } | null {
  let directory = projectRoot;
  for (;;) {
    const path =
      directory === '.' || directory === ''
        ? DIRECTORY_BUILD_PROPS
        : join(directory, DIRECTORY_BUILD_PROPS);
    const version = tree.exists(path)
      ? tree.read(path, 'utf-8')?.match(VERSION_ELEMENT)?.[1]
      : undefined;
    if (version) {
      return { path, version };
    }
    if (directory === '.' || directory === '') {
      return null;
    }
    directory = dirname(directory);
  }
}

/**
 * Version actions of the .NET packages: the version lives in the `<Version>` of the nearest
 * `Directory.Build.props`.
 */
export default class DotnetVersionActions extends VersionActions {
  /** No manifest under the project root: the props file is shared and found by walking up. */
  validManifestFilenames: string[] | null = null;

  /**
   * Fails when no `Directory.Build.props` above the project holds a `<Version>`.
   *
   * @param tree - The tree to read from.
   */
  override async validate(tree: Tree): Promise<void> {
    this._requireVersionProps(tree);
  }

  /**
   * Reads the current version from the `<Version>` of the nearest `Directory.Build.props`.
   *
   * @param tree - The tree to read from.
   * @returns The current version and the path of the props file.
   */
  async readCurrentVersionFromSourceManifest(
    tree: Tree
  ): Promise<{ currentVersion: string; manifestPath: string }> {
    const props = this._requireVersionProps(tree);
    return { currentVersion: props.version, manifestPath: props.path };
  }

  /**
   * Not supported: the version comes from the git tag, or from the props file on a first release.
   *
   * @returns Always `null`, Nx release then reports the resolver as unsupported.
   */
  async readCurrentVersionFromRegistry(): Promise<null> {
    return null;
  }

  /**
   * Project references carry no version.
   *
   * @returns No current version and no dependency collection.
   */
  async readCurrentVersionOfDependency(): Promise<{
    currentVersion: string | null;
    dependencyCollection: string | null;
  }> {
    return { currentVersion: null, dependencyCollection: null };
  }

  /**
   * Writes the new version to the `<Version>` of the nearest `Directory.Build.props`.
   *
   * @param tree - The tree to write to.
   * @param newVersion - The version to write.
   * @returns The log line of the update.
   */
  async updateProjectVersion(tree: Tree, newVersion: string): Promise<string[]> {
    const props = this._requireVersionProps(tree);
    const content = tree.read(props.path, 'utf-8') ?? '';
    tree.write(props.path, content.replace(VERSION_ELEMENT, `<Version>${newVersion}</Version>`));
    return [`✍️  New version ${newVersion} written to ${props.path}`];
  }

  /**
   * Project references carry no version: nothing to update.
   *
   * @returns No log line.
   */
  async updateProjectDependencies(): Promise<string[]> {
    return [];
  }

  private _requireVersionProps(tree: Tree): { path: string; version: string } {
    const root = this.projectGraphNode.data.root;
    const props = findVersionProps(tree, root);
    if (!props) {
      throw new Error(
        `The project "${this.projectGraphNode.name}" has no ${DIRECTORY_BUILD_PROPS} with a <Version> in ${root} or above it.`
      );
    }
    return props;
  }
}
