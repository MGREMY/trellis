---
name: Forms
order: 2
sourceUrl: 'https://github.com/mgremy/trellis/tree/main/packages/angular/ng-primitives'
---

# Forms

The form components (checkbox, switch, combobox, number field, date pickers, color picker, input
OTP, pagination) implement `ControlValueAccessor`: they work with the reactive forms
(`[formControl]`, `formControlName`), the template-driven forms (`ngModel`) and the signal forms
(`[formField]`). The form field displays the label, the description and the errors of the control it
contains. An error is shown when its validator fails, once the user has changed the value.

With the reactive forms:

```angular-html
<div mgFormField>
  <label mgLabel>Email</label>
  <input
    mgInput
    type="email"
    [formControl]="email" />
  <p
    mgError
    mgErrorValidator="required">
    This field is required.
  </p>
</div>
```

With the signal forms (`@angular/forms/signals`), the validators are declared in the schema of the
form, and the errors are matched by their `kind`:

```typescript
import { email, form, FormField, FormRoot, required } from '@angular/forms/signals';

@Component({
  imports: [FormRoot, FormField, MgFormField, MgLabel, MgInput, MgError],
  template: `
    <form [formRoot]="form">
      <div mgFormField>
        <label mgLabel>Email</label>
        <input
          mgInput
          type="email"
          [formField]="form.email" />
        <p
          mgError
          mgErrorValidator="required">
          This field is required.
        </p>
        <p
          mgError
          mgErrorValidator="email">
          This field must be an email.
        </p>
      </div>
    </form>
  `,
})
export class SignUp {
  readonly model = signal({ email: '' });
  readonly form = form(this.model, (path) => {
    required(path.email);
    email(path.email);
  });
}
```
