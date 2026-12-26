import { httpResource } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, effect, inject, input, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { problemMessage } from '../../../core/api/problem';
import { RestaurantsApi } from '../../../core/api/restaurants-api';
import { safeValue } from '../../../core/api/safe-value';
import { RestaurantDetail } from '../../../core/models';
import { ToastService } from '../../../core/toast/toast-service';

/** A avaliação que os autores escrevem juntos. Qualquer um deles pode publicar e editar. */
@Component({
  selector: 'app-joint-review-form-page',
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './joint-review-form-page.html',
  styleUrl: './joint-review-form-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class JointReviewFormPage {
  protected readonly safeValue = safeValue;

  private readonly api = inject(RestaurantsApi);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);

  /** Parâmetro de rota :slug */
  readonly slug = input.required<string>();

  protected readonly saving = signal(false);

  protected readonly restaurant = httpResource<RestaurantDetail>(() =>
    this.api.urls.bySlug(this.slug()),
  );

  protected readonly form = inject(NonNullableFormBuilder).group({
    text: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(4000)]],
  });
  protected readonly text = this.form.controls.text;

  constructor() {
    effect(() => this.text.reset(safeValue(this.restaurant)?.jointReview ?? ''));
  }

  protected save(): void {
    if (this.text.invalid) {
      this.text.markAsTouched();
      return;
    }
    this.send(this.text.value.trim(), 'Avaliação publicada!');
  }

  protected remove(): void {
    if (confirm('Excluir a avaliação de vocês dois?')) this.send(null, 'A avaliação foi removida.');
  }

  private send(text: string | null, message: string): void {
    const restaurant = safeValue(this.restaurant);
    if (!restaurant) return;

    this.saving.set(true);
    this.api.saveJointReview(restaurant.id, text).subscribe({
      next: () => {
        this.toast.success(message);
        void this.router.navigate(['/restaurantes', restaurant.slug]);
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.toast.error(problemMessage(error));
      },
    });
  }
}
