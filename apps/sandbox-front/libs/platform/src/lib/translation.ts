import { injectConfig } from './config';

import { TranslationSource } from '@mgremy/core';
import { moduleSources } from '@mgremy/core/modules';
import { httpSource, provideTranslation } from '@mgremy/core/translation';

import localeEn from '@angular/common/locales/en';
import localeFr from '@angular/common/locales/fr';
import { inject, InjectionToken } from '@angular/core';

/** Translations of the shell, given by `provideShell()`: the platform does not know the shell */
export const SHELL_TRANSLATIONS = new InjectionToken<TranslationSource>('SHELL_TRANSLATIONS');

/** Translations of the shell, of the active modules (under their id), then of the application (`public/i18n`) */
export const provideAppTranslation = () =>
  provideTranslation(() => ({
    languages: [
      { code: 'en-US', locale: localeEn },
      { code: 'fr-FR', locale: localeFr },
    ],
    defaultLanguage: injectConfig().defaultLanguage,
    sources: [inject(SHELL_TRANSLATIONS), ...moduleSources(), httpSource()],
  }));
