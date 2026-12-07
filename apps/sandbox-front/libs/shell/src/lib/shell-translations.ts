import { TranslationSource } from '@mgremy/core';

const LANGUAGES: Readonly<Record<string, () => Promise<{ default: object }>>> = {
  'en-US': () => import('../i18n/en-US.json'),
  'fr-FR': () => import('../i18n/fr-FR.json'),
};

/** Translations of the shell, and of what the modules share: errors, tables, pagination */
export const shellTranslations: TranslationSource = async (lang) =>
  (await (LANGUAGES[lang] ?? LANGUAGES['en-US'])()).default;
