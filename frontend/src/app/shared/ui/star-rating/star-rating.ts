import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { RatingPipe } from '../../pipes';

type StarFill = 'full' | 'half' | 'empty';

/** Exibe uma nota de 0 a 5 com estrelas (inclui meia estrela). */
@Component({
  selector: 'app-star-rating',
  imports: [RatingPipe],
  templateUrl: './star-rating.html',
  styleUrl: './star-rating.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    role: 'img',
    '[attr.aria-label]': 'ariaLabel()',
    '[class]': '"size-" + size()',
  },
})
export class StarRating {
  readonly value = input.required<number | null>();
  readonly size = input<'sm' | 'md' | 'lg'>('md');
  readonly showValue = input(false);

  protected readonly stars = computed<StarFill[]>(() => {
    const value = this.value() ?? 0;
    return [1, 2, 3, 4, 5].map((star) =>
      value >= star ? 'full' : value >= star - 0.5 ? 'half' : 'empty',
    );
  });

  protected readonly ariaLabel = computed(() =>
    this.value() == null ? 'Sem avaliação' : `Nota ${this.value()} de 5`,
  );
}
