import { App } from './app';

import { TestBed } from '@angular/core/testing';

describe('App', () => {
  it('counts the clicks on its mgButton', async () => {
    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    const button: HTMLButtonElement = fixture.nativeElement.querySelector('button');

    expect(button.getAttribute('data-mg-slot')).toBe('button');
    expect(button.textContent).toContain('Clicked 0 times');

    button.click();
    await fixture.whenStable();

    expect(button.textContent).toContain('Clicked 1 times');
  });
});
