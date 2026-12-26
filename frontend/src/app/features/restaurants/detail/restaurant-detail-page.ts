import { DatePipe, NgOptimizedImage } from '@angular/common';
import { HttpErrorResponse, httpResource } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, effect, inject, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { RestaurantsApi } from '../../../core/api/restaurants-api';
import { AuthStore } from '../../../core/auth/auth-store';
import { PageMetaStrategy } from '../../../core/seo/page-meta';
import { REVIEW_CRITERIA, RestaurantDetail, Review, VISIT_TYPES } from '../../../core/models';
import { ImageUrlPipe, PriceLevelPipe, RatingLabelPipe, RatingPipe } from '../../../shared/pipes';
import { EmptyState } from '../../../shared/ui/empty-state/empty-state';
import { StarRating } from '../../../shared/ui/star-rating/star-rating';
import { safeValue } from '../../../core/api/safe-value';

@Component({
  selector: 'app-restaurant-detail-page',
  imports: [
    RouterLink,
    DatePipe,
    NgOptimizedImage,
    ImageUrlPipe,
    PriceLevelPipe,
    RatingLabelPipe,
    RatingPipe,
    StarRating,
    EmptyState,
  ],
  templateUrl: './restaurant-detail-page.html',
  styleUrl: './restaurant-detail-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RestaurantDetailPage {
  protected readonly safeValue = safeValue;

  private readonly api = inject(RestaurantsApi);
  protected readonly auth = inject(AuthStore);

  /** Parâmetro de rota :slug */
  readonly slug = input.required<string>();

  protected readonly restaurant = httpResource<RestaurantDetail>(() =>
    this.api.urls.bySlug(this.slug()),
  );
  protected readonly criteria = REVIEW_CRITERIA;

  protected readonly visitType = computed(() => {
    const type = safeValue(this.restaurant)?.visitType;
    return VISIT_TYPES.find(({ value }) => value === type);
  });

  protected readonly notFound = computed(() => {
    const error = this.restaurant.error();
    return error instanceof HttpErrorResponse && error.status === 404;
  });

  protected readonly myReview = computed(() => {
    const userId = this.auth.user()?.id;
    return safeValue(this.restaurant)?.reviews.find((r) => r.authorId === userId) ?? null;
  });

  constructor() {
    const pageMeta = inject(PageMetaStrategy);
    effect(() => {
      const restaurant = safeValue(this.restaurant);
      if (restaurant) pageMeta.describeRestaurant(restaurant);
    });
  }

  protected hasCriteria(review: Review): boolean {
    return this.criteria.some((c) => review[c.key] != null);
  }

  protected initial(name: string): string {
    return name.trim().charAt(0).toUpperCase();
  }
}
