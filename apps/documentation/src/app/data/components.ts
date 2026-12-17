import { injectContentFiles } from '@analogjs/content';

interface ComponentAttributes {
  name: string;
  package: string;
}

/** The page of a component (src/content/ng-primitives/components) */
export interface ComponentPage {
  /** File name, also the name of its playground and metadata: `button`, `date-picker`... */
  slug: string;
  name: string;
  package: string;
}

/**
 * Lists the components, sorted by name. Must be called in an injection context.
 * @returns The components
 */
export function injectComponents(): ComponentPage[] {
  return injectContentFiles<ComponentAttributes>((file) =>
    file.filename.includes('/content/ng-primitives/components/')
  )
    .map((file) => ({
      slug: file.filename.split('/').pop()?.replace(/\.md$/, '') ?? '',
      name: file.attributes.name,
      package: file.attributes.package,
    }))
    .sort((a, b) => a.name.localeCompare(b.name));
}
