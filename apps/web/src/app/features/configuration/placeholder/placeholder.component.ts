import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { ActivatedRoute } from '@angular/router';

interface PlaceholderContent {
  eyebrow: string;
  title: string;
  description: string;
  badge: string;
}

@Component({
  selector: 'lf-placeholder',
  templateUrl: './placeholder.component.html',
  styleUrl: './placeholder.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class PlaceholderComponent {
  private readonly route = inject(ActivatedRoute);

  readonly content = this.route.snapshot.data as PlaceholderContent;
}
