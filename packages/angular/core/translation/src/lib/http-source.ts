import { TranslationSource } from '@mgremy/core';

import { HttpBackend, HttpClient } from '@angular/common/http';
import { inject } from '@angular/core';

/**
 * Source loading `<path><language>.json` over HTTP. The request bypasses the application interceptors.
 *
 * @param path - Folder of the files, relative to the base href (`i18n/` by default)
 */
export function httpSource(path = 'i18n/'): TranslationSource {
  return (lang) => new HttpClient(inject(HttpBackend)).get<object>(`${path}${lang}.json`);
}
