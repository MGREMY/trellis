import { AppMessage } from '../toast/app-toast';
import { ApiError, ApiProblem } from './api-problem';

import { PlatformErrors } from '@mgremy/core/models';

const PLATFORM_CODES: ReadonlySet<string> = new Set(Object.values(PlatformErrors));

const STATUS_KEYS: Readonly<Record<number, string>> = {
  0: 'errors.offline',
  403: 'errors.forbidden',
  404: 'errors.not_found',
  409: 'errors.conflict',
};

/**
 * Finds the message of an error that no module has handled. The codes of the modules are not translated here: only the
 * module knows them.
 */
export function toMessage(error: ApiError | undefined, status: number): AppMessage {
  const { code, params } = (error ?? {}) as ApiProblem;

  if (code && PLATFORM_CODES.has(code)) {
    return { text: `errors.${code}`, params: params ?? undefined };
  }

  return { text: STATUS_KEYS[status] ?? (status >= 500 ? 'errors.server' : 'errors.unknown') };
}
