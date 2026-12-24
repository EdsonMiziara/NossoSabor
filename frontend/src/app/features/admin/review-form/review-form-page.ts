import { httpResource } from '@angular/common/http';
import { NgOptimizedImage } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  input,
  signal,
} from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { problemMessage } from '../../../core/api/problem';
import { RestaurantsApi } from '../../../core/api/restaurants-api';
import { AuthStore } from '../../../core/auth/auth-store';
import { REVIEW_CRITERIA, RestaurantDetail, SaveReviewRequest } from '../../../core/models';
import { ToastService } from '../../../core/toast/toast-service';
import { ImageUrlPipe } from '../../../shared/pipes';
import { RatingInput } from '../../../shared/ui/rating-input/rating-input';
import { safeValue } from '../../../core/api/safe-value';

@Component({
  selector: 'app-review-form-page',
  imports: [NgOptimizedImage, ReactiveFormsModule, RouterLink, RatingInput, ImageUrlPipe],
  templateUrl: './review-form-page.html',
  styleUrl: './review-form-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ReviewFormPage {
  protected readonly safeValue = safeValue;

  private readonly api = inject(RestaurantsApi);
  private readonly auth = inject(AuthStore);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);
  private readonly fb = inject(NonNullableFormBuilder);

  /** Parâmetro de rota :slug */
  readonly slug = input.required<string>();

  protected readonly criteria = REVIEW_CRITERIA;
  protected readonly saving = signal(false);

  protected readonly restaurant = httpResource<RestaurantDetail>(() =>
    this.api.urls.bySlug(this.slug()),
  );

  protected readonly myReview = computed(() => {
    const userId = this.auth.user()?.id;
    return safeValue(this.restaurant)?.reviews.find((r) => r.authorId === userId) ?? null;
  });

  /** A avaliação do(a) parceiro(a), para referência (não editável). */
  protected readonly partnerReviews = computed(() => {
    const userId = this.auth.user()?.id;
    return safeValue(this.restaurant)?.reviews.filter((r) => r.authorId !== userId) ?? [];
  });

  protected readonly form = this.fb.group({
    rating: this.fb.control<number | null>(null, Validators.required),
    food: this.fb.control<number | null>(null),
    service: this.fb.control<number | null>(null),
    ambience: this.fb.control<number | null>(null),
    value: this.fb.control<number | null>(null),
    highlightDish: ['', Validators.maxLength(120)],
    comment: ['', Validators.maxLength(4000)],
  });

  constructor() {
    effect(() => {
      const review = this.myReview();
      if (!review) return;
      this.form.reset({
        rating: review.rating,
        food: review.food,
        service: review.service,
        ambience: review.ambience,
        value: review.value,
        highlightDish: review.highlightDish ?? '',
        comment: review.comment ?? '',
      });
    });
  }

  protected save(): void {
    const restaurant = safeValue(this.restaurant);
    if (!restaurant) return;
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.saving.set(true);
    this.api.saveMyReview(restaurant.id, this.toRequest()).subscribe({
      next: (saved) => {
        this.toast.success('Avaliação publicada!');
        void this.router.navigate(['/restaurantes', saved.slug]);
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.toast.error(problemMessage(error));
      },
    });
  }

  protected remove(): void {
    const restaurant = safeValue(this.restaurant);
    if (!restaurant || !confirm('Excluir a sua avaliação deste restaurante?')) return;

    this.saving.set(true);
    this.api.deleteMyReview(restaurant.id).subscribe({
      next: () => {
        this.toast.success('Sua avaliação foi removida.');
        void this.router.navigate(['/restaurantes', restaurant.slug]);
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.toast.error(problemMessage(error));
      },
    });
  }

  private toRequest(): SaveReviewRequest {
    const v = this.form.getRawValue();
    return {
      rating: v.rating!,
      food: v.food,
      service: v.service,
      ambience: v.ambience,
      value: v.value,
      highlightDish: v.highlightDish.trim() || null,
      comment: v.comment.trim() || null,
    };
  }
}
