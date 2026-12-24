import { NgOptimizedImage } from '@angular/common';
import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { RestaurantSummary } from '../../../core/models';
import { ImageUrlPipe, PriceLevelPipe, RatingPipe } from '../../pipes';
import { StarRating } from '../star-rating/star-rating';

@Component({
  selector: 'app-restaurant-card',
  imports: [RouterLink, NgOptimizedImage, ImageUrlPipe, PriceLevelPipe, RatingPipe, StarRating],
  templateUrl: './restaurant-card.html',
  styleUrl: './restaurant-card.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RestaurantCard {
  readonly restaurant = input.required<RestaurantSummary>();
  /** Destaque visual maior (usado no primeiro card da home). */
  readonly featured = input(false);
  /** Baixa a foto primeiro, para os cards que já aparecem ao abrir a página. */
  readonly priority = input(false);
}
