import { MgAvatar } from '../mg-avatar/mg-avatar';

import { avatarFallback } from '@mgremy/styles';
import {
  injectAvatarFallbackState,
  NgpAvatarFallback,
  provideAvatarFallbackState,
} from 'ng-primitives/avatar';

import { computed, Directive, inject } from '@angular/core';

/** Content shown in an avatar while its image is loading or when it failed to load */
@Directive({
  selector: '[mgAvatarFallback]',
  providers: [provideAvatarFallbackState()],
  host: {
    'data-mg-slot': 'avatar-fallback',
    '[class]': 'classes()',
  },
  hostDirectives: [
    {
      directive: NgpAvatarFallback,
      inputs: ['ngpAvatarFallbackDelay:mgAvatarFallbackDelay'],
    },
  ],
  exportAs: 'mgAvatarFallback',
})
export class MgAvatarFallback {
  private readonly _avatar = inject(MgAvatar);
  readonly state = injectAvatarFallbackState();

  /** Variant of the avatar: the part follows it */
  readonly variant = this._avatar.variant;

  protected readonly classes = computed(() => avatarFallback({ variant: this.variant() }));
}
