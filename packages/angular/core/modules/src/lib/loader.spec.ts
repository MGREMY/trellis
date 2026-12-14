import { load } from './loader';

class Page {}

describe('load', () => {
  it('should take the value out of the default export of a file', async () => {
    expect(await load(() => Promise.resolve({ default: Page }))).toBe(Page);
  });

  it('should give a class as it is', async () => {
    expect(await load(() => Promise.resolve(Page))).toBe(Page);
  });

  it('should give a list as it is', async () => {
    const routes = [{ path: '' }];

    expect(await load(() => Promise.resolve(routes))).toBe(routes);
  });
});
