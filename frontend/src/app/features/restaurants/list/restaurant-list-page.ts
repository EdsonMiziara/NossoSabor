import { httpResource } from '@angular/common/http';
import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject,
  input,
  linkedSignal,
  numberAttribute,
} from '@angular/core';
import { takeUntilDestroyed, toObservable } from '@angular/core/rxjs-interop';
import { Router } from '@angular/router';
import { debounceTime, distinctUntilChanged, skip } from 'rxjs';
import { RestaurantsApi } from '../../../core/api/restaurants-api';
import { PagedResult, RestaurantSort, RestaurantSummary } from '../../../core/models';
import { EmptyState } from '../../../shared/ui/empty-state/empty-state';
import { RestaurantCard } from '../../../shared/ui/restaurant-card/restaurant-card';
import { RestaurantMap } from '../map/restaurant-map';
import { safeValue } from '../../../core/api/safe-value';

const PAGE_SIZE = 12;
const SORTS: { value: RestaurantSort; label: string }[] = [
  { value: 'recent', label: 'Visitados recentemente' },
  { value: 'rating', label: 'Melhor avaliados' },
  { value: 'name', label: 'Ordem alfabética' },
];

/** A URL é a fonte da verdade dos filtros: ?busca=&culinaria=&ordem=&pagina= */
@Component({
  selector: 'app-restaurant-list-page',
  imports: [RestaurantCard, RestaurantMap, EmptyState],
  templateUrl: './restaurant-list-page.html',
  styleUrl: './restaurant-list-page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RestaurantListPage {
  protected readonly safeValue = safeValue;

  private readonly api = inject(RestaurantsApi);
  private readonly router = inject(Router);

  // Query params (ligados pelo withComponentInputBinding)
  readonly busca = input<string>();
  readonly culinaria = input<string>();
  readonly ordem = input<RestaurantSort>();
  readonly pagina = input(1, { transform: (v: unknown) => numberAttribute(v, 1) });

  protected readonly sorts = SORTS;
  protected readonly sort = computed(() => this.ordem() ?? 'recent');

  /** Texto digitado; acompanha a URL mas pode ser editado livremente. */
  protected readonly searchText = linkedSignal(() => this.busca() ?? '');

  protected readonly cuisines = httpResource<string[]>(() => this.api.urls.cuisines, {
    defaultValue: [],
  });

  protected readonly results = httpResource<PagedResult<RestaurantSummary>>(() => ({
    url: this.api.urls.list,
    params: {
      search: this.busca() ?? '',
      cuisine: this.culinaria() ?? '',
      sort: this.sort(),
      page: this.pagina(),
      pageSize: PAGE_SIZE,
    },
  }));

  protected readonly totalPages = computed(() => {
    const total = safeValue(this.results)?.total ?? 0;
    return Math.max(1, Math.ceil(total / PAGE_SIZE));
  });

  protected readonly hasPlacesOnMap = computed(
    () => safeValue(this.results)?.items.some((r) => r.latitude !== null) ?? false,
  );

  protected readonly hasFilters = computed(() => !!this.busca() || !!this.culinaria());

  constructor() {
    toObservable(this.searchText)
      .pipe(skip(1), debounceTime(300), distinctUntilChanged(), takeUntilDestroyed())
      .subscribe((busca) => this.updateQuery({ busca: busca.trim() || null }));
  }

  protected selectCuisine(cuisine: string | null): void {
    this.updateQuery({ culinaria: cuisine === this.culinaria() ? null : cuisine });
  }

  protected selectSort(sort: string): void {
    this.updateQuery({ ordem: sort === 'recent' ? null : sort });
  }

  protected goToPage(page: number): void {
    void this.router.navigate([], {
      queryParams: { pagina: page > 1 ? page : null },
      queryParamsHandling: 'merge',
    });
  }

  protected clearFilters(): void {
    this.searchText.set('');
    this.updateQuery({ busca: null, culinaria: null });
  }

  /** Qualquer mudança de filtro volta para a página 1. */
  private updateQuery(params: Record<string, string | null>): void {
    void this.router.navigate([], {
      queryParams: { ...params, pagina: null },
      queryParamsHandling: 'merge',
      replaceUrl: true,
    });
  }
}
