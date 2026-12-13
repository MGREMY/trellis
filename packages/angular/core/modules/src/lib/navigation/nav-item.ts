import { Requirement } from '@mgremy/core/auth';

/** Entry of the navigation. */
export interface NavItem<TRequirement = Requirement> {
  /** Translation key */
  readonly label: string;
  /** Route of the entry, from the root of the application. Not set for a group */
  readonly path?: string;
  /** Icon, as the shell reads it: an SVG (the constant of an icon library) or a name */
  readonly icon?: string;
  /** Section of the navigation, among those of the shell */
  readonly section?: string;
  /** Position among its siblings, the lowest first. Last when not set */
  readonly order?: number;
  /** What the user must have to see the entry, on top of the requirements of its module and of its parents */
  readonly requirement?: TRequirement;
  /** Entries below this one */
  readonly children?: readonly NavItem<TRequirement>[];
}
