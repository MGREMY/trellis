---
name: Translations
order: 7
---

# Translations

A module has its own texts, one file by language. They are loaded with the module, only when it is
active.

## The files

> libs/modules/blogs/feature/src/i18n/en-US.json

```json
{
  "nav": {
    "title": "Blogs"
  },
  "list": {
    "title": "Blogs",
    "new": "New blog"
  },
  "fields": {
    "title": "Title",
    "content": "Content",
    "created_at": "Created on"
  },
  "detail": {
    "edit": "Edit",
    "delete": "Delete",
    "delete_title": "Delete “{{ title }}”?",
    "delete_text": "This cannot be undone.",
    "deleted": "The blog has been deleted"
  },
  "form": {
    "new_title": "New blog",
    "edit_title": "Edit the blog",
    "save": "Save",
    "cancel": "Cancel",
    "saved": "“{{ title }}” is saved"
  },
  "errors": {
    "not_found": "This blog does not exist",
    "title_taken": "Another blog is already named “{{ title }}”"
  }
}
```

> libs/modules/blogs/feature/src/i18n/fr-FR.json

```json
{
  "nav": {
    "title": "Blogs"
  },
  "list": {
    "title": "Blogs",
    "new": "Nouveau blog"
  },
  "fields": {
    "title": "Titre",
    "content": "Contenu",
    "created_at": "Créé le"
  },
  "detail": {
    "edit": "Modifier",
    "delete": "Supprimer",
    "delete_title": "Supprimer « {{ title }} » ?",
    "delete_text": "Cette action est irréversible.",
    "deleted": "Le blog a été supprimé"
  },
  "form": {
    "new_title": "Nouveau blog",
    "edit_title": "Modifier le blog",
    "save": "Enregistrer",
    "cancel": "Annuler",
    "saved": "« {{ title }} » est enregistré"
  },
  "errors": {
    "not_found": "Ce blog n'existe pas",
    "title_taken": "Un autre blog s'appelle déjà « {{ title }} »"
  }
}
```

The generator has already declared both in the descriptor:

> libs/modules/blogs/feature/src/module.ts

```typescript
translations: {
  'en-US': () => import('./i18n/en-US.json'),
  'fr-FR': () => import('./i18n/fr-FR.json'),
},
```

## The keys

The application places the texts of a module under its id. The file says `list.title`, and
everything else says `blogs.list.title`: the pages, the routes, the descriptor.

Never write `blogs` in the file: the key would be `blogs.blogs.list.title`.

The generated modules sort their keys this way:

| Key                      | Holds                           |
| ------------------------ | ------------------------------- |
| `nav`                    | The entries of the menu         |
| `list`, `detail`, `form` | The texts of each page          |
| `fields`                 | The names of the properties     |
| `errors`                 | The messages of the error codes |

Some texts are shared, from `libs/platform`: `table.*` and `pagination.*` for the lists,
`validation.*` for the forms, `errors.*` for the codes of the platform. Use them before writing your
own.

## Use them

In a template, with the pipe of [ngx-translate](https://ngx-translate.org):

```angular-html
{{ 'blogs.list.title' | translate }}
{{ 'blogs.detail.delete_title' | translate: { title: current.title } }}
```

The second one fills `{{ title }}` in the text.

In a class, give the key: the toasts, the menu, the breadcrumb, the search and the notifications
translate it themselves.

```typescript
this._toast.success({ text: 'blogs.form.saved', params: { title: saved.title } });
```

When you need the text itself, see [translation](/trellis/front/packages/translation).

## Check them

A test fails when a key is missing in one language:

```bash
pnpm exec nx test blogs-feature
```

When the module has no file for the language of the user, it shows the first one of `translations`,
here `en-US`.
