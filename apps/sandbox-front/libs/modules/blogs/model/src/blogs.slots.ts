import { defineSlot } from '@mgremy/core/models';

/** Tabs that the other modules add to the page of a blog */
export const BLOG_DETAIL_TABS = defineSlot<{ blogId: string }>('blogs.detail.tabs');
