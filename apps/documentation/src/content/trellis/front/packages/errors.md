---
name: Errors
order: 4
sourceUrl: 'https://github.com/mgremy/trellis/tree/main/packages/angular/core/src/lib/errors'
---

# Errors

**createErrorHandling()** creates the handling of the failed HTTP requests: the error is turned into
the error type of the application, the request can react to it, and the user is told.

## Configuration

> platform.ts

```typescript
export const { provideErrorHandling } = createErrorHandling({
  parse: (response) => ProblemDetailsSchema.safeParse(response.error).data,
  notify: (error, response) => inject(Toast).error(error?.title ?? response.statusText),
});
```

> app.config.ts

```typescript
export const appConfig: ApplicationConfig = {
  providers: [provideHttpClient(withInterceptors([errorInterceptor])), provideErrorHandling()],
};
```

- **parse** builds the error of the application from the response, for instance with
  **ProblemDetailsSchema**, the [RFC 9457](https://www.rfc-editor.org/rfc/rfc9457) problem sent by
  the API.
- **notify** tells the user, in an injection context. It does not run when the handler of the
  request returned **'handled'**.

A **parse**, a handler or a **notify** that fails is logged and never replaces the HTTP error: the
error is always rethrown, the very same instance, once the handler of the request is done, without
waiting for **notify**. When **parse** fails, the handler and **notify** receive **undefined**.

**errorInterceptor** requires **provideErrorHandling()**.

## Handling an error for a request

**onApiError()** gives a request its handler (an **ApiErrorHandler**), which runs before **notify**.
It accepts **undefined**: a service can pass on the optional handler it receives.

```typescript
this.http.post('/api/users', user, {
  context: onApiError<AppError>((error) => {
    if (hasErrorCode(error, 'users.name_taken')) {
      this.nameTaken.set(true);
      return 'handled'; // no notification
    }
  }),
});
```

**hasErrorCode(error, code)** tells whether an error carries a code. The API is not localized: its
errors are stable codes, to be translated by the application. The codes shared by the platform are
in **PlatformErrors** of [@mgremy/core/models](/trellis/front/packages/models).
