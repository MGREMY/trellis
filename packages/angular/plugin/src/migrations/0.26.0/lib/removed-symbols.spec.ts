import { reportRemovedSymbols } from './removed-symbols';
import { rewriteFile } from './workspace.testing';

const run = (source: string) => rewriteFile(source, (file, warnings) => reportRemovedSymbols(file, warnings));

describe('reportRemovedSymbols', () => {
  it('lists what 0.26 removed from @mgremy/core, with the line and what replaces it', async () => {
    const { warnings, text } = await run(`import {
  provideStorageConfig,
  PaginationContainer,
  CONFIG_SERVICE,
} from '@mgremy/core';
`);

    expect(warnings).toEqual([
      expect.stringContaining(
        'feature.ts:3 PaginationContainer no longer exists in @mgremy/core: it now belongs to the application'
      ),
      expect.stringContaining(
        'feature.ts:4 CONFIG_SERVICE no longer exists in @mgremy/core: the configuration is a createConfig()'
      ),
    ]);
    expect(text).toContain('PaginationContainer');
  });

  it('lists the removed models and the guards entry point', async () => {
    const { warnings } = await run(`import { ZProblemResponse, BffUserSchema } from '@mgremy/core/models';
import { authGuard } from '@mgremy/core/guards';
`);

    expect(warnings).toEqual([
      expect.stringContaining(
        'feature.ts:1 ZProblemResponse no longer exists in @mgremy/core/models: use ZProblemDetails'
      ),
      expect.stringContaining('feature.ts:2 @mgremy/core/guards no longer exists'),
    ]);
  });

  it('says nothing of what still exists, nor of the other modules', async () => {
    const { warnings } = await run(`import { AUTH_SERVICE, createAuth, toString } from '@mgremy/core';
import { PaginationContainer } from './pagination';
import { TRANSLATION_SERVICE } from '@mgremy/core';
`);

    expect(warnings).toEqual([]);
  });
});
