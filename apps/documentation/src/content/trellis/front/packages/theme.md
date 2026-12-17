---
name: Theme
order: 10
sourceUrl: 'https://github.com/mgremy/trellis/tree/main/packages/angular/core/src/lib/services/theme.ts'
---

# Theme

**THEME_SERVICE** is an **InjectionToken**, handling application visual theme value and providing a
way to change it.

## Configuration

In order to configure **THEME_SERVICE**, you need to call **provideTheme()**. You can give it a
custom **IThemeService** implementation: `provideTheme({ service: MyThemeService })`.

```typescript
export const appConfig: ApplicationConfig = {
  providers: [provideStorage(), provideTheme()],
};
```

> **provideTheme()** requires **provideStorage()**: the chosen theme is stored.

An app initializer applies the theme before the first render. Without a stored choice, the system
preference (`prefers-color-scheme`) is used. The theme sets the `dark` or the `light` class on
`<html>`: the components of **@mgremy/ng-primitives** follow it (see
[Theming](/ng-primitives/styles/theming)), and Tailwind follows it too with this variant in the
stylesheet of the application:

```css
@custom-variant dark (&:where(.dark, .dark *));
```

## Usage

```typescript
const themeService = inject(THEME_SERVICE);

themeService.theme(); // Signal<'light' | 'dark'>
themeService.setTheme('dark');
themeService.toggle();
```
