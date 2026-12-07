import { moveBffUser } from './bff-user';
import { rewriteFile } from './workspace.testing';

const run = (source: string) => rewriteFile(source, (file) => moveBffUser(file));

describe('moveBffUser', () => {
  it('imports BffUser from @mgremy/core/models, merged with the import that exists', async () => {
    const { text } = await run(
      `import { BffUser, provideStorageConfig } from '@mgremy/core';\nimport { Role } from '@mgremy/core/models';\nexport type U = BffUser;\n`
    );

    expect(text).toBe(
      `import { provideStorageConfig } from '@mgremy/core';\nimport { Role, BffUser } from '@mgremy/core/models';\nexport type U = BffUser;\n`
    );
  });

  it('keeps the alias, and drops the import that has nothing else', async () => {
    const { text } = await run(`import { BffUser as User } from '@mgremy/core';\nexport type U = User;\n`);

    expect(text).toBe(`import { BffUser as User } from '@mgremy/core/models';\nexport type U = User;\n`);
  });

  it('keeps the type-only imports', async () => {
    const declaration = await run(`import type { BffUser } from '@mgremy/core';\nexport type U = BffUser;\n`);
    const specifier = await run(
      `import { type BffUser, provideStorageConfig } from '@mgremy/core';\nexport type U = BffUser;\n`
    );

    expect(declaration.text).toContain("import type { BffUser } from '@mgremy/core/models';");
    expect(specifier.text).toContain("import { type BffUser } from '@mgremy/core/models';");
    expect(specifier.text).toContain("import { provideStorageConfig } from '@mgremy/core';");
  });

  it('leaves the files that do not import it, and the ones that already moved', async () => {
    const source = `import { BffUser } from '@mgremy/core/models';\nexport type U = BffUser;\n`;

    expect((await run(source)).text).toBe(source);
  });
});
