import { httpResource } from '@angular/common/http';
import { NgOptimizedImage } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { problemMessage } from '../../../core/api/problem';
import { RestaurantsApi } from '../../../core/api/restaurants-api';
import { AuthStore } from '../../../core/auth/auth-store';
import { PagedResult, RestaurantSummary, Stats } from '../../../core/models';
import { ToastService } from '../../../core/toast/toast-service';
import { ImageUrlPipe, RatingPipe } from '../../../shared/pipes';
import { EmptyState } from '../../../shared/ui/empty-state/empty-state';
import { StarRating } from '../../../shared/ui/star-rating/star-rating';
import { safeValue } from '../../../core/api/safe-value';

@Component({
  selector: 'app-dashboard-page',
  imports: [RouterLink, NgOptimizedImage, ImageUrlPipe, RatingPipe, StarRating, EmptyState],
  templateUrl: './dashboard-page.html',
  styleUrl: './dashboard-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class DashboardPage {
  protected readonly safeValue = safeValue;

  private readonly api = inject(RestaurantsApi);
  private readonly toast = inject(ToastService);
  protected readonly auth = inject(AuthStore);

  protected readonly deletingId = signal<string | null>(null);

  protected readonly stats = httpResource<Stats>(() => this.api.urls.stats);
  protected readonly restaurants = httpResource<PagedResult<RestaurantSummary>>(() => ({
    url: this.api.urls.list,
    params: { sort: 'recent', pageSize: 50 },
  }));

  protected reload(): void {
    this.restaurants.reload();
    this.stats.reload();
  }

  protected remove(restaurant: RestaurantSummary): void {
    if (
      !confirm(
        `Excluir "${restaurant.name}" e todas as avaliações dele? Isso não pode ser desfeito.`,
      )
    )
      return;

    this.deletingId.set(restaurant.id);
    this.api.delete(restaurant.id).subscribe({
      next: () => {
        this.deletingId.set(null);
        this.toast.success(`"${restaurant.name}" foi excluído.`);
        this.reload();
      },
      error: (error: unknown) => {
        this.deletingId.set(null);
        this.toast.error(problemMessage(error));
      },
    });
  }
}
