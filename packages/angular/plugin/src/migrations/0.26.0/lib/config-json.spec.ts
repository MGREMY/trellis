import { findConfigJson, renameConfigKeys } from './config-json';
import { createWorkspace } from './workspace.testing';

import { readJson } from '@nx/devkit';

describe('renameConfigKeys', () => {
  it('renames the keys of 0.25, keeping their value and their order, and the other keys', () => {
    const tree = createWorkspace({
      'config.json': JSON.stringify({
        FEATURE: 'on',
        API_URL: '${APP_API_URL}',
        DEFAULT_LANGUAGE: 'en-US',
        other: 1,
      }),
    });

    expect(renameConfigKeys(tree, 'config.json')).toBe(true);
    expect(Object.entries(readJson(tree, 'config.json'))).toEqual([
      ['FEATURE', 'on'],
      ['apiUrl', '${APP_API_URL}'],
      ['defaultLanguage', 'en-US'],
      ['other', 1],
    ]);
  });

  it('keeps a key whose new name exists already, and changes nothing twice', () => {
    const tree = createWorkspace({ 'config.json': '{ "API_URL": "a", "apiUrl": "b" }' });

    renameConfigKeys(tree, 'config.json');
    expect(readJson(tree, 'config.json')).toEqual({ API_URL: 'a', apiUrl: 'b' });

    tree.write('config.json', '{"apiUrl":"a"}');
    renameConfigKeys(tree, 'config.json');
    expect(tree.read('config.json', 'utf-8')).toBe('{"apiUrl":"a"}');
  });

  it('says it is not a JSON object', () => {
    const tree = createWorkspace({ 'a.json': '[]', 'b.json': 'nope' });

    expect(renameConfigKeys(tree, 'a.json')).toBe(false);
    expect(renameConfigKeys(tree, 'b.json')).toBe(false);
  });

  it('does not take the keys of the prototype for keys of 0.25', () => {
    const tree = createWorkspace({ 'config.json': '{ "constructor": 1 }' });

    renameConfigKeys(tree, 'config.json');

    expect(readJson(tree, 'config.json')).toEqual({ constructor: 1 });
  });
});

describe('findConfigJson', () => {
  it('looks in public, then in src', () => {
    const tree = createWorkspace({ 'apps/a/src/assets/config.json': '{}' });
    expect(findConfigJson(tree, 'apps/a')).toBe('apps/a/src/assets/config.json');

    tree.write('apps/a/public/assets/config.json', '{}');
    expect(findConfigJson(tree, 'apps/a')).toBe('apps/a/public/assets/config.json');
    expect(findConfigJson(tree, 'apps/b')).toBeUndefined();
  });
});
