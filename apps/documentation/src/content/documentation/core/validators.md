---
name: Validators
sourceUrl: 'https://github.com/mgremy/trellis/tree/main/packages/angular/core/validators'
---

# Validators

**@mgremy/core/validators** bundles reusable form validators.

## controlMatchValidator

**controlMatchValidator** is a group validator checking that every given control has the same value
(e.g. a password and its confirmation).

### Usage

```typescript
readonly form = new FormGroup(
  {
    password: new FormControl(''),
    confirmPassword: new FormControl(''),
  },
  { validators: controlMatchValidator('password', 'confirmPassword') }
);
```

> When the values differ, the group has the error
> `{ controlDoNotMatch: ['password', 'confirmPassword'] }`.
