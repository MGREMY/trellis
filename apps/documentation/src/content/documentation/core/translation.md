---
name: Translation
order: 6
sourceUrl: 'https://github.com/mgremy/trellis/tree/main/packages/angular/core/translation'
---

# Translation

**@mgremy/core/translation** handles the current language and the translations of the application.
**TRANSLATION_SERVICE**, the token of its service, is in **@mgremy/core**, so that the pipes work
without any translation library.

> The default implementation uses [ngx-translate](https://ngx-translate.org), an optional peer
> dependency: `pnpm add @ngx-translate/core`.

## Configuration

Call **provideTranslation()**. It requires **provideStorageConfig()** and, for **httpSource()**,
**provideHttpClient()**. Give it the options, or a function returning them: the function runs in an
injection context, so it can read the [configuration](/documentation/core/config).

```typescript
import localeEn from '@angular/common/locales/en';
import localeFr from '@angular/common/locales/fr';

export const appConfig: ApplicationConfig = {
  providers: [
    provideTranslation(() => ({
      languages: [
        { code: 'en-US', locale: localeEn },
        { code: 'fr-FR', locale: localeFr },
      ],
      defaultLanguage: injectConfig().defaultLanguage,
      sources: [httpSource()],
    })),
  ],
};
```

An app initializer loads the current language before the first render: the stored choice, then
**defaultLanguage**, then the first language. A source that fails stops the startup. The `lang`
attribute of `&lt;html&gt;` follows the current language.

### Options

|      name       |             type              |     default value      |
| :-------------: | :---------------------------: | :--------------------: |
|    languages    |   **TranslationLanguage[]**   |       (required)       |
| defaultLanguage |          **string**           |     first language     |
|     sources     |    **TranslationSource[]**    |                        |
|     service     | **Type<ITranslationService>** | **TranslationService** |

- The **locale** of a language (`@angular/common/locales/*`) is registered for the pipes (date,
  number...).
- A **TranslationSource** is a function of the language returning its translations (a value, a
  promise or an Observable), run in an injection context. The sources run in parallel and their
  results are deep-merged in order: the last one wins.
- **httpSource(path = 'i18n/')** loads **i18n/en-US.json**, relative to the base href, through
  **HttpBackend** (the application interceptors do not apply to it).

## Usage

```typescript
const translationService = inject(TRANSLATION_SERVICE);

translationService.currentLanguage(); // Signal<string>
translationService.setLanguage('fr-FR'); // ignored (with a warning) when not in `languages`
translationService.instant('some.key', { name: 'John' });
```
