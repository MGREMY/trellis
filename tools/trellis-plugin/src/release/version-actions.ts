/**
 * Nx release version actions of every released project, wired once at the release group level
 * (`release.version.versionActions` of `nx.json`).
 *
 * The npm and NuGet packages share one fixed release group, so that they always have the same
 * version, and a group has a single version actions implementation. This one gives each project the
 * implementation of its technology: the .NET projects (tag `dotnet`, set by the `NxTag` items of
 * `packages/dotnet/Directory.Build.props`) get {@link DotnetVersionActions}, the others the
 * JavaScript one of `@nx/js`. A new technology adds its own branch.
 */
import DotnetVersionActions from './dotnet-version-actions';

import JsVersionActions from '@nx/js/src/release/version-actions';

/** Updates the lock file once every project is versioned, as the JavaScript implementation does. */
export { afterAllProjectsVersioned } from '@nx/js/src/release/version-actions';

/** Tag of the .NET projects, read to give them {@link DotnetVersionActions}. */
export const DOTNET_TAG = 'dotnet';

type VersionActionsArgs = ConstructorParameters<typeof JsVersionActions>;

/**
 * Version actions of any released project: Nx creates one per project, and gets the instance of the
 * implementation matching the technology of the project.
 */
export default class TrellisVersionActions {
  /**
   * Creates the version actions of a project, returned in place of this object.
   *
   * @param releaseGroup - The release group of the project.
   * @param projectGraphNode - The project being versioned.
   * @param finalConfigForProject - The release configuration of the project.
   */
  constructor(...[releaseGroup, projectGraphNode, finalConfigForProject]: VersionActionsArgs) {
    // A constructor returning an object gives that object to `new`: Nx uses the implementation as is
    return projectGraphNode.data.tags?.includes(DOTNET_TAG)
      ? new DotnetVersionActions(releaseGroup, projectGraphNode, finalConfigForProject)
      : new JsVersionActions(releaseGroup, projectGraphNode, finalConfigForProject);
  }
}
