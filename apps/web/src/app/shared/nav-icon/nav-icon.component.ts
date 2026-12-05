import {
  ChangeDetectionStrategy,
  Component,
  input,
} from '@angular/core';

import { NavigationIconName } from '../../core/navigation/navigation.model';

@Component({
  selector: 'lf-nav-icon',
  templateUrl: './nav-icon.component.html',
  styleUrl: './nav-icon.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NavIconComponent {
  readonly name = input.required<NavigationIconName>();
}
