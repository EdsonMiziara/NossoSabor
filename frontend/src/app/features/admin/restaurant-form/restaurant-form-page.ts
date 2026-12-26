import { httpResource } from '@angular/common/http';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  effect,
  inject,
  input,
  signal,
} from '@angular/core';
import {
  FormControl,
  NonNullableFormBuilder,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { Observable } from 'rxjs';
import { problemMessage } from '../../../core/api/problem';
import { RestaurantsApi } from '../../../core/api/restaurants-api';
import {
  Coordinates,
  PriceLevel,
  RestaurantDetail,
  SaveRestaurantRequest,
  VISIT_TYPES,
  VisitType,
} from '../../../core/models';
import { AuthStore } from '../../../core/auth/auth-store';
import { ToastService } from '../../../core/toast/toast-service';
import { ImageUpload } from '../image-upload/image-upload';
import { coordinatesValidator, formatCoordinates, parseCoordinates } from './coordinates';
import { safeValue } from '../../../core/api/safe-value';

const NO_COORDINATES: Coordinates = { latitude: null, longitude: null };
const URL_PATTERN = /^https?:\/\/\S+$/i;

@Component({
  selector: 'app-restaurant-form-page',
  imports: [ReactiveFormsModule, RouterLink, ImageUpload],
  templateUrl: './restaurant-form-page.html',
  styleUrl: './restaurant-form-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RestaurantFormPage {
  protected readonly safeValue = safeValue;

  private readonly api = inject(RestaurantsApi);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);
  private readonly auth = inject(AuthStore);

  /** Parâmetro de rota; ausente ao criar um novo restaurante. */
  readonly slug = input<string>();

  protected readonly isEdit = computed(() => !!this.slug());
  protected readonly saving = signal(false);
  protected readonly today = new Date().toISOString().slice(0, 10);
  protected readonly priceLevels: PriceLevel[] = [1, 2, 3, 4];
  protected readonly visitTypes = VISIT_TYPES;

  protected readonly existing = httpResource<RestaurantDetail>(() => {
    const slug = this.slug();
    return slug ? this.api.urls.bySlug(slug) : undefined;
  });

  protected readonly cuisines = httpResource<string[]>(() => this.api.urls.cuisines, {
    defaultValue: [],
  });

  private readonly fb = inject(NonNullableFormBuilder);

  protected readonly form = this.fb.group({
    name: ['', [Validators.required, Validators.maxLength(120)]],
    summary: ['', [Validators.required, Validators.maxLength(1000)]],
    cuisine: ['', Validators.maxLength(60)],
    city: ['Uberaba', Validators.maxLength(80)],
    address: ['', Validators.maxLength(200)],
    coordinates: ['', coordinatesValidator],
    priceLevel: this.fb.control<PriceLevel | null>(null),
    visitedOn: [''],
    visitType: this.fb.control<VisitType | null>(null),
    addedByMe: false,
    coverImageUrl: this.fb.control<string | null>(null),
    instagramUrl: ['', Validators.pattern(URL_PATTERN)],
    mapsUrl: ['', Validators.pattern(URL_PATTERN)],
  });

  constructor() {
    effect(() => {
      const r = safeValue(this.existing);
      if (!r) return;
      this.form.reset({
        name: r.name,
        summary: r.summary,
        cuisine: r.cuisine ?? '',
        city: r.city ?? '',
        address: r.address ?? '',
        coordinates: formatCoordinates(r),
        priceLevel: r.priceLevel,
        visitedOn: r.visitedOn ?? '',
        visitType: r.visitType,
        coverImageUrl: r.coverImageUrl,
        instagramUrl: r.instagramUrl ?? '',
        mapsUrl: r.mapsUrl ?? '',
      });
    });
  }

  /** Clicar na opção já marcada desmarca. */
  protected toggle<T>(control: FormControl<T | null>, value: T): void {
    control.setValue(control.value === value ? null : value);
    control.markAsDirty();
  }

  protected save(): void {
    // Antes da validação: a foto em envio também deixa o formulário inválido, mas sem erro em nenhum campo.
    if (this.form.controls.coverImageUrl.hasError('uploading')) {
      this.toast.error('Aguarde o envio da foto terminar.');
      return;
    }

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const existing = safeValue(this.existing);
    // Na edição, nunca cair no "criar": isso duplicaria o restaurante se ele não carregou.
    if (this.isEdit() && !existing) {
      this.toast.error(
        'Não foi possível carregar o restaurante. Recarregue a página e tente de novo.',
      );
      return;
    }

    const request = this.toRequest();
    const save$: Observable<RestaurantDetail> = existing
      ? this.api.update(existing.id, request)
      : this.api.create(request);

    this.saving.set(true);
    save$.subscribe({
      next: (saved) => {
        this.form.markAsPristine();
        if (existing) {
          this.toast.success('Restaurante atualizado!');
          void this.router.navigate(['/restaurantes', saved.slug]);
        } else if (!this.auth.canPublish()) {
          this.toast.success('Restaurante cadastrado!');
          void this.router.navigate(['/restaurantes', saved.slug]);
        } else {
          this.toast.success('Restaurante cadastrado! Agora é só dar a sua nota.');
          void this.router.navigate(['/painel/restaurantes', saved.slug, 'avaliar']);
        }
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.toast.error(problemMessage(error));
      },
    });
  }

  protected invalid(name: keyof typeof this.form.controls): boolean {
    const control = this.form.controls[name];
    return control.touched && control.invalid;
  }

  private toRequest(): SaveRestaurantRequest {
    const v = this.form.getRawValue();
    const orNull = (value: string) => value.trim() || null;

    return {
      name: v.name.trim(),
      summary: v.summary.trim(),
      cuisine: orNull(v.cuisine),
      city: orNull(v.city),
      address: orNull(v.address),
      ...(parseCoordinates(v.coordinates) ?? NO_COORDINATES),
      priceLevel: v.priceLevel,
      visitedOn: orNull(v.visitedOn),
      visitType: v.visitType,
      addedByMe: v.addedByMe,
      coverImageUrl: v.coverImageUrl,
      instagramUrl: orNull(v.instagramUrl),
      mapsUrl: orNull(v.mapsUrl),
    };
  }
}
