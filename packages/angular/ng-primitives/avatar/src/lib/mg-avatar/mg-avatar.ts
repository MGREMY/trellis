import { createMgConfig } from '@mgremy/ng-primitives';
import { avatar, type AvatarVariant } from '@mgremy/styles';
import { injectAvatarState, NgpAvatar, provideAvatarState } from 'ng-primitives/avatar';

import { computed, Directive, input } from '@angular/core';

/** Default values of the avatar inputs, overridable through the application config */
export type MgAvatarConfig = {
  variant: AvatarVariant;
};

/** Provides and injects the avatar config. Provide it to change the default values for a scope; inject it to read the values in effect */
export const [provideMgAvatarConfig, injectMgAvatarConfig] = createMgConfig<MgAvatarConfig>(
  'avatar',
  { variant: 'default' }
);

/** Root of the avatar: a user picture with a fallback */
@Directive({
  selector: '[mgAvatar]',
  providers: [provideAvatarState()],
  host: {
    'data-mg-slot': 'avatar',
    '[class]': 'classes()',
  },
  hostDirectives: [NgpAvatar],
  exportAs: 'mgAvatar',
})
export class MgAvatar {
  readonly config = injectMgAvatarConfig();
  readonly state = injectAvatarState();

  /**
   * Color variant of the component and of its parts. Defaults to the `variant` of the application config.
   * @default 'default'
   */
  readonly variant = input<AvatarVariant>(this.config.variant);

  protected readonly classes = computed(() => avatar({ variant: this.variant() }));
}
