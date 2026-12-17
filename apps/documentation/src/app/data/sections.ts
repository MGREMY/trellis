import { SidebarSection } from '../components/app-sidebar';

import { injectContentFiles } from '@analogjs/content';

interface PageAttributes {
  name?: string;
  order?: number;
  attrOnly?: boolean;
}

/** A folder of pages, shown as a section of the sidebar */
export interface SectionFolder {
  /** Path from the folder of the documentation, empty for its root */
  folder: string;
  title: string;
}

/**
 * Builds the sidebar of a documentation: a section per folder, in the given order, its pages as links, the index
 * first. Must be called in an injection context.
 * @param documentation The folder of the documentation in `src/content`
 * @param folders The folders to show
 * @returns The sections
 */
export function injectSections(documentation: string, folders: SectionFolder[]): SidebarSection[] {
  const root = `/content/${documentation}/`;
  const pages = injectContentFiles<PageAttributes>((file) => file.filename.includes(root))
    .filter((file) => !file.attributes.attrOnly)
    .map((file) => {
      const segments = file.filename.split(root)[1].replace(/\.md$/, '').split('/');
      const name = segments.pop() ?? '';
      const isIndex = name === 'index';

      return {
        folder: segments.join('/'),
        label: file.attributes.name ?? name,
        path: ['', documentation, ...segments, ...(isIndex ? [] : [name])].join('/'),
        order: isIndex ? -Infinity : (file.attributes.order ?? Infinity),
      };
    });

  return folders.map(({ folder, title }) => ({
    title,
    links: pages
      .filter((page) => page.folder === folder)
      .sort((a, b) => (a.order === b.order ? a.label.localeCompare(b.label) : a.order - b.order))
      .map(({ label, path }) => ({ label, path })),
  }));
}
