---
name: Pipes
sourceUrl: 'https://github.com/mgremy/trellis/tree/main/packages/angular/core/pipes'
---

# Pipes

**@mgremy/core/pipes** bundles reusable pipes.

## arrayFilter

**arrayFilter** (**ArrayFilterPipe**) takes a predicate as a first parameter, and either **single**
or **multiple** as a second.

In **single** mode, the pipe returns the first matching item (**undefined** when none matches),
whereas **multiple** returns an array of every matching item.

### Usage

```angular-html
<some-component [item]="list | arrayFilter: myFilter : 'single'" />
<some-component [items]="list | arrayFilter: myFilter : 'multiple'" />
```

```typescript
function myFilter<T>(x: T): boolean {
  // Some condition returning if the item passes the filter or not
}
```

## localizedDate

**localizedDate** (**LocalizedDatePipe**) takes the format and the timezone of Angular's
**DatePipe**, and formats the date with the current locale (**CURRENT_LOCALE**, a token of
**@mgremy/core**): the current language when the [translations](/trellis/front/packages/translation)
are provided, **LOCALE_ID** otherwise. The pipe works without them.

### Usage

```angular-html
{{ someDate | localizedDate }} {{ someDate | localizedDate: 'short' }}
```

## enumKeyValuePair

**enumKeyValuePair** (**EnumKeyValuePairPipe**) takes a numeric **enum** and returns one
`{ key, value }` pair per member, the key being its name and the value its number.

### Usage

```angular-html
@for (item of MyEnum | enumKeyValuePair; track $index) {
  {{ item.key }} : {{ item.value }}
}
```

```typescript
enum MyEnum {
  ITEM1,
  ITEM2,
  ITEM3,
}
```

## firstLetterUpper

**firstLetterUpper** (**FirstLetterUpperPipe**) upper-cases the first letter of a string and leaves
the rest as it is. An empty, **null** or **undefined** value gives an empty string.

### Usage

```angular-html
{{ 'some string' | firstLetterUpper }}
```
