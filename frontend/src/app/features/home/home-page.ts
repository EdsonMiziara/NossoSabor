import { httpResource } from '@angular/common/http';
import { NgOptimizedImage } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { RestaurantsApi } from '../../core/api/restaurants-api';
import { PagedResult, RestaurantSummary, Stats } from '../../core/models';
import { ImageUrlPipe, RatingPipe } from '../../shared/pipes';
import { EmptyState } from '../../shared/ui/empty-state/empty-state';
import { RestaurantCard } from '../../shared/ui/restaurant-card/restaurant-card';
import { StarRating } from '../../shared/ui/star-rating/star-rating';
import { safeValue } from '../../core/api/safe-value';

@Component({
  selector: 'app-home-page',
  imports: [
    RouterLink,
    NgOptimizedImage,
    RestaurantCard,
    StarRating,
    EmptyState,
    ImageUrlPipe,
    RatingPipe,
  ],
  templateUrl: './home-page.html',
  styleUrl: './home-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class HomePage {
  protected readonly safeValue = safeValue;

  private readonly api = inject(RestaurantsApi);

  protected readonly stats = httpResource<Stats>(() => this.api.urls.stats);

  protected readonly recent = httpResource<PagedResult<RestaurantSummary>>(() => ({
    url: this.api.urls.list,
    params: { sort: 'recent', pageSize: 6 },
  }));

  protected readonly topRated = httpResource<PagedResult<RestaurantSummary>>(() => ({
    url: this.api.urls.list,
    params: { sort: 'rating', pageSize: 3 },
  }));

  protected readonly ranked = computed(() =>
    (safeValue(this.topRated)?.items ?? []).filter((r) => r.averageRating != null),
  );
}
