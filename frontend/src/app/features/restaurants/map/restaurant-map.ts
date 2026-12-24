import {
  afterNextRender,
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  ElementRef,
  inject,
  input,
  signal,
  viewChild,
} from '@angular/core';
import { toObservable, takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router } from '@angular/router';
import { catchError, combineLatest, EMPTY, switchMap } from 'rxjs';
import type { Map as MapLibreMap, Marker } from 'maplibre-gl';
import { RestaurantsApi } from '../../../core/api/restaurants-api';
import { RestaurantSummary } from '../../../core/models';
import { loadMapLibre, MapLibre } from './load-maplibre';

const STYLE_URL = 'https://tiles.openfreemap.org/styles/positron';
/** Espaço para o nome do restaurante caber dentro do mapa. */
const PIN_MARGIN = { top: 48, bottom: 48, left: 96, right: 96 };
const UBERABA: [longitude: number, latitude: number] = [-47.9319, -19.7472];

/** Mapa com os restaurantes que têm coordenadas. Só baixa a biblioteca quando é criado. */
@Component({
  selector: 'app-restaurant-map',
  template: `
    @if (failed()) {
      <p class="failure" role="status">
        O mapa não abriu agora, mas todos os restaurantes estão na lista acima.
      </p>
    } @else {
      <div #canvas class="canvas" role="region" aria-label="Mapa dos restaurantes"></div>
    }
  `,
  styleUrl: './restaurant-map.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RestaurantMap {
  private readonly api = inject(RestaurantsApi);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  readonly search = input<string>();
  readonly cuisine = input<string>();

  protected readonly failed = signal(false);

  private readonly canvas = viewChild<ElementRef<HTMLElement>>('canvas');
  private readonly filters$ = combineLatest({
    search: toObservable(this.search),
    cuisine: toObservable(this.cuisine),
  });
  private markers: Marker[] = [];

  constructor() {
    afterNextRender(() => {
      this.open().catch(() => this.failed.set(true));
    });
  }

  private async open(): Promise<void> {
    const library = await loadMapLibre();
    const container = this.canvas()?.nativeElement;
    if (!container || this.destroyRef.destroyed) return;

    const map = new library.Map({
      container,
      style: STYLE_URL,
      center: UBERABA,
      zoom: 12,
      // Rolar a página com o dedo ou a roda do mouse não prende o visitante no mapa.
      cooperativeGestures: true,
      locale: {
        'CooperativeGesturesHandler.WindowsHelpText': 'Use Ctrl + rolagem para aproximar o mapa',
        'CooperativeGesturesHandler.MacHelpText': 'Use ⌘ + rolagem para aproximar o mapa',
        'CooperativeGesturesHandler.MobileHelpText': 'Use dois dedos para mover o mapa',
        'NavigationControl.ZoomIn': 'Aproximar',
        'NavigationControl.ZoomOut': 'Afastar',
        'AttributionControl.ToggleAttribution': 'Mostrar créditos do mapa',
      },
    });
    this.destroyRef.onDestroy(() => map.remove());
    map.addControl(new library.NavigationControl({ showCompass: false }));

    // Sem o estilo não há mapa; a falha de um pedaço isolado não impede o resto de aparecer.
    map.on('error', () => {
      if (!map.isStyleLoaded() && !map.getStyle()) this.failed.set(true);
    });

    this.filters$
      .pipe(
        switchMap((filters) =>
          this.api.listAll(filters).pipe(
            catchError(() => {
              this.failed.set(true);
              return EMPTY;
            }),
          ),
        ),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe((restaurants) => this.showRestaurants(library, map, restaurants));
  }

  private showRestaurants(
    { LngLatBounds, Marker }: MapLibre,
    map: MapLibreMap,
    restaurants: RestaurantSummary[],
  ): void {
    this.markers.forEach((marker) => marker.remove());
    this.markers = [];

    const bounds = new LngLatBounds();
    for (const restaurant of restaurants) {
      const { latitude, longitude } = restaurant;
      if (latitude === null || longitude === null) continue;

      const position: [number, number] = [longitude, latitude];
      const element = this.createLink(restaurant);
      this.markers.push(new Marker({ element }).setLngLat(position).addTo(map));
      bounds.extend(position);
    }

    if (!bounds.isEmpty())
      map.fitBounds(bounds, { padding: PIN_MARGIN, maxZoom: 15, animate: false });
  }

  private createLink({ name, slug }: RestaurantSummary): HTMLAnchorElement {
    const link = document.createElement('a');
    link.className = 'map-pin';
    link.href = `/restaurantes/${slug}`;
    link.textContent = name;
    link.addEventListener('click', (event) => {
      // Ctrl/⌘ + clique continua abrindo em outra aba.
      if (event.ctrlKey || event.metaKey || event.shiftKey) return;
      event.preventDefault();
      void this.router.navigateByUrl(`/restaurantes/${slug}`);
    });
    return link;
  }
}
