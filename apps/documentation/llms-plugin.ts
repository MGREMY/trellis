import type { ComponentGroup } from './src/app/data/metadata';

import type { Plugin } from 'vite';

import { globSync, readFileSync } from 'fs';
import { basename, join } from 'path';

/** Address of the site, unknown at build time: replaced by the one of the request, by nginx and the dev server */
const SITE = '__SITE_URL__';
const CONTENT = join(__dirname, 'src/content');
const METADATA = join(__dirname, '../../tmp/packages');

interface Section {
  /** Folder of `src/content` */
  folder: string;
  title: string;
}

interface Page {
  folder: string;
  name: string;
  order: number;
  /** Address of the page on the site */
  route: string;
  /** Address of its Markdown */
  file: string;
  body: string;
}

const COMMON: Section[] = [
  { folder: 'trellis', title: 'Getting started' },
  { folder: 'trellis/guides', title: 'Guides' },
];

/** The two documentations for the AI agents, with their sections in the order of the sidebar */
const DOCUMENTATIONS = [
  {
    path: 'trellis/back',
    title: 'Trellis, the .NET back',
    summary: 'The `dotnet new` templates and the MGremy.* packages.',
    sections: [
      ...COMMON,
      { folder: 'trellis/back/application', title: 'Back-end application' },
      { folder: 'trellis/back/module', title: 'Back-end module' },
      { folder: 'trellis/back/packages', title: '.NET packages' },
    ],
  },
  {
    path: 'trellis/front',
    title: 'Trellis, the Angular front',
    summary: 'The Nx generators, the @mgremy/* packages and the styled components.',
    sections: [
      ...COMMON,
      { folder: 'trellis/front/application', title: 'Front-end application' },
      { folder: 'trellis/front/module', title: 'Front-end module' },
      { folder: 'trellis/front/packages', title: 'Angular packages' },
      { folder: 'ng-primitives', title: 'ng-primitives' },
      { folder: 'ng-primitives/styles', title: 'Styles' },
      { folder: 'ng-primitives/components', title: 'Components' },
    ],
  },
];

/**
 * Publishes the documentation for the AI agents: the Markdown of every page next to it (`<page>.md`), and for the back
 * and the front an `llms.txt` (the list of the pages) and an `llms-full.txt` (all of them in one file).
 */
export function llmsPlugin(): Plugin {
  return {
    name: 'llms-plugin',
    applyToEnvironment: (environment) => environment.config.consumer === 'client',
    configureServer(server) {
      server.middlewares.use((request, response, next) => {
        const path = request.url?.split('?')[0].slice(1) ?? '';
        const file = /\.(md|txt)$/.test(path) ? buildLlmsFiles().get(path) : undefined;

        if (file === undefined) return next();

        response.setHeader('Content-Type', 'text/plain; charset=utf-8');
        response.end(file.replaceAll(SITE, `http://${request.headers.host}`));
      });
    },
    generateBundle() {
      for (const [fileName, source] of buildLlmsFiles()) {
        this.emitFile({ type: 'asset', fileName, source });
      }
    },
  };
}

/**
 * Builds the files for the AI agents.
 * @returns The content of each file, by its path on the site
 */
export function buildLlmsFiles(): Map<string, string> {
  const pages = readPages();
  const files = new Map(pages.map((page) => [page.file, page.body]));

  for (const { path, title, summary, sections } of DOCUMENTATIONS) {
    const content = sections.map((section) => ({
      title: section.title,
      pages: pages
        .filter((page) => page.folder === section.folder)
        .sort((a, b) => a.order - b.order || a.name.localeCompare(b.name)),
    }));
    const header = `# ${title}\n\n> ${summary}\n`;

    files.set(
      `${path}/llms.txt`,
      [
        header,
        ...content.map(
          (section) =>
            `## ${section.title}\n\n${section.pages
              .map((page) => `- [${page.name}](${SITE}/${page.file}): ${introduction(page.body)}`)
              .join('\n')}\n`
        ),
      ].join('\n')
    );
    files.set(
      `${path}/llms-full.txt`,
      [header, ...content.flatMap((section) => section.pages.map((page) => page.body))].join('\n')
    );
  }

  return files;
}

function readPages(): Page[] {
  const pages = globSync('**/*.md', { cwd: CONTENT }).map((path) => {
    const file = path.replaceAll('\\', '/');
    const [, attributes, body] =
      /^---\n(.*?)\n---\n+(.*)$/s.exec(readFileSync(join(CONTENT, file), 'utf8')) ?? [];

    if (!attributes) throw new Error(`${file} has no front matter`);

    const isIndex = basename(file) === 'index.md';
    const order = /^order: (\d+)$/m.exec(attributes)?.[1];

    return {
      file,
      folder: file.split('/').slice(0, -1).join('/'),
      route: `/${file.replace(/(\/index)?\.md$/, '')}`,
      name: /^name: '?(.*?)'?$/m.exec(attributes)?.[1] ?? basename(file, '.md'),
      order: isIndex ? -1 : Number(order ?? Number.MAX_SAFE_INTEGER),
      body: replaceElements(body),
    };
  });
  const files = new Map(pages.map(({ route, file }) => [route, file]));

  // The links between the pages go to their Markdown
  return pages.map((page) => ({
    ...page,
    body: page.body.replace(/\]\((\/[^)#]*)(#[^)]*)?\)/g, (link, route, anchor = '') =>
      files.has(route) ? `](${SITE}/${files.get(route)}${anchor})` : link
    ),
  }));
}

/** Replaces the `app-*` elements of a page, which only a browser can render, by what they show */
function replaceElements(body: string): string {
  return body
    .replace(/<app-playground name="(.+?)"><\/app-playground>/g, (_, name) =>
      codeBlock(join(__dirname, `src/playgrounds/${name}.ts`))
    )
    .replace(/<app-examples name="(.+?)"><\/app-examples>/g, (_, name) =>
      globSync(join(__dirname, `src/examples/${name}/*.ts`))
        .sort()
        .map(codeBlock)
        .join('\n\n')
    )
    .replace(/<app-metadata name="(.+?)"><\/app-metadata>/g, (_, name) => describeApi(name))
    .replace(/<app-palette><\/app-palette>\n+/g, '');
}

function codeBlock(path: string): string {
  return `\`\`\`typescript\n${readFileSync(path, 'utf8').trim()}\n\`\`\``;
}

function describeApi(name: string): string {
  const [path] = globSync(`**/metadata/${name}.json`, { cwd: METADATA });

  if (!path) throw new Error(`No metadata for ${name}: run "pnpm exec nx sync"`);

  const group: ComponentGroup = JSON.parse(readFileSync(join(METADATA, path), 'utf8'));

  return group.directives
    .map(({ name, selector, exportAs, description, inputs, outputs }) =>
      [
        `### ${name}\n`,
        ...(description ? [`${oneLine(description)}\n`] : []),
        `- Selector: \`${selector}\``,
        ...(exportAs ? [`- Exported as: \`${exportAs}\``] : []),
        ...inputs.map((input) => {
          const type = input.kind === 'enum' ? input.values?.map(quote).join(' | ') : input.type;
          const details = [
            input.required && 'Required.',
            input.description && oneLine(input.description),
            input.defaultValue && `Default: \`${input.defaultValue}\`.`,
          ];

          return `- Input \`${input.name}\`: \`${type}\`. ${details.filter(Boolean).join(' ')}`.trim();
        }),
        ...outputs.map((output) =>
          `- Output \`${output.name}\`: \`${output.type}\`. ${oneLine(output.description ?? '')}`.trim()
        ),
      ].join('\n')
    )
    .join('\n\n');
}

function quote(value: string | number | boolean): string {
  return typeof value === 'string' ? `'${value}'` : String(value);
}

function oneLine(text: string): string {
  return text.replace(/\s+/g, ' ').trim();
}

/** First paragraph of a page, without its links */
function introduction(body: string): string {
  const paragraph = body.split(/\n{2,}/).find((block) => !block.startsWith('#')) ?? '';

  return oneLine(paragraph.replace(/\[(.+?)\]\(.+?\)/gs, '$1'));
}
