import { TRANSLATION_SERVICE } from '@mgremy/core';
import { MgButton } from '@mgremy/ng-primitives/button';
import {
  MgMenu,
  MgMenuItemRadio,
  MgMenuItemRadioGroup,
  MgMenuTrigger,
} from '@mgremy/ng-primitives/menu';

import { NgIcon, provideIcons } from '@ng-icons/core';
import { heroLanguage } from '@ng-icons/heroicons/outline';
import { TranslatePipe } from '@ngx-translate/core';

import { ChangeDetectionStrategy, Component, inject } from '@angular/core';

/** Choice of the language, each one written in itself */
@Component({
  selector: 'app-language-menu',
  imports: [
    MgButton,
    MgMenu,
    MgMenuItemRadio,
    MgMenuItemRadioGroup,
    MgMenuTrigger,
    NgIcon,
    TranslatePipe,
  ],
  template: `
    <button
      mgButton
      variant="ghost"
      type="button"
      [mgMenuTrigger]="menu"
      [attr.aria-label]="'shell.language' | translate">
      <ng-icon
        name="heroLanguage"
        size="20"
        aria-hidden="true" />
    </button>

    <ng-template #menu>
      <div mgMenu>
        <div
          mgMenuItemRadioGroup
          class="flex flex-col"
          [mgMenuItemRadioGroupValue]="translation.currentLanguage()"
          (mgMenuItemRadioGroupValueChange)="translation.setLanguage($event)">
          @for (language of languages; track language.code) {
            <button
              mgMenuItemRadio
              class="px-2 py-1 text-left"
              type="button"
              [mgMenuItemRadioValue]="language.code"
              [class.font-semibold]="language.code === translation.currentLanguage()"
              [lang]="language.code">
              {{ language.name }}
            </button>
          }
        </div>
      </div>
    </ng-template>
  `,
  providers: [provideIcons({ heroLanguage })],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LanguageMenu {
  protected readonly translation = inject(TRANSLATION_SERVICE);

  protected readonly languages = this.translation.languages.map((code) => ({
    code,
    name: new Intl.DisplayNames([code], { type: 'language' }).of(code) ?? code,
  }));
}
