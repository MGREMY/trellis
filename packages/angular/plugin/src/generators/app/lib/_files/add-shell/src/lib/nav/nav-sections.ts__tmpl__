import { NavItem } from '@mgremy/core/modules';

/** Sections of the navigation, in order. The modules choose one of them; the entries without a known one go to `other` */
const SECTIONS = ['content', 'admin', 'other'] as const;

/** A section and its entries */
export interface NavSection {
  readonly id: (typeof SECTIONS)[number];
  readonly items: readonly NavItem[];
}

/** Groups the entries by section, without the empty ones */
export function toSections(items: readonly NavItem[]): NavSection[] {
  const sectionOf = (item: NavItem) => SECTIONS.find((id) => id === item.section) ?? 'other';

  return SECTIONS.map((id) => ({
    id,
    items: items.filter((item) => sectionOf(item) === id),
  })).filter((section) => section.items.length > 0);
}
