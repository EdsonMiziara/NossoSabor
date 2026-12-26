import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { EMPTY, expand, Observable, reduce } from 'rxjs';
import {
  PagedResult,
  RestaurantDetail,
  RestaurantListQuery,
  RestaurantSummary,
  SaveRestaurantRequest,
  SaveReviewRequest,
  Stats,
} from '../models';
import { API_URL } from './api-url';

/** Máximo que a API devolve por página. */
const MAX_PAGE_SIZE = 50;

/** Monta HttpParams ignorando valores vazios. */
export function toParams(query: object): HttpParams {
  const entries = Object.entries(query).filter(
    ([, v]) => v !== undefined && v !== null && v !== '',
  );
  return new HttpParams({
    fromObject: Object.fromEntries(entries.map(([k, v]) => [k, String(v)])),
  });
}

@Injectable({ providedIn: 'root' })
export class RestaurantsApi {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = inject(API_URL);
  private readonly baseUrl = `${this.apiUrl}/api/restaurants`;

  /** URLs públicas, usadas também pelos httpResource das páginas. */
  readonly urls = {
    list: this.baseUrl,
    cuisines: `${this.baseUrl}/cuisines`,
    bySlug: (slug: string) => `${this.baseUrl}/${encodeURIComponent(slug)}`,
    stats: `${this.apiUrl}/api/stats`,
  };

  list(query: RestaurantListQuery = {}): Observable<PagedResult<RestaurantSummary>> {
    return this.http.get<PagedResult<RestaurantSummary>>(this.urls.list, {
      params: toParams(query),
    });
  }

  /** Percorre todas as páginas da lista. */
  listAll(
    query: Omit<RestaurantListQuery, 'page' | 'pageSize'> = {},
  ): Observable<RestaurantSummary[]> {
    const fetchPage = (page: number) => this.list({ ...query, page, pageSize: MAX_PAGE_SIZE });

    return fetchPage(1).pipe(
      expand(({ page, total }) => (page * MAX_PAGE_SIZE < total ? fetchPage(page + 1) : EMPTY)),
      reduce((all, { items }) => [...all, ...items], [] as RestaurantSummary[]),
    );
  }

  getBySlug(slug: string): Observable<RestaurantDetail> {
    return this.http.get<RestaurantDetail>(this.urls.bySlug(slug));
  }

  stats(): Observable<Stats> {
    return this.http.get<Stats>(this.urls.stats);
  }

  create(request: SaveRestaurantRequest): Observable<RestaurantDetail> {
    return this.http.post<RestaurantDetail>(this.baseUrl, request);
  }

  update(id: string, request: SaveRestaurantRequest): Observable<RestaurantDetail> {
    return this.http.put<RestaurantDetail>(`${this.baseUrl}/${id}`, request);
  }

  delete(id: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }

  saveMyReview(restaurantId: string, request: SaveReviewRequest): Observable<RestaurantDetail> {
    return this.http.put<RestaurantDetail>(`${this.baseUrl}/${restaurantId}/reviews/me`, request);
  }

  /** Sem texto, a avaliação conjunta é removida. */
  saveJointReview(restaurantId: string, text: string | null): Observable<RestaurantDetail> {
    return this.http.put<RestaurantDetail>(`${this.baseUrl}/${restaurantId}/reviews/joint`, {
      text,
    });
  }

  deleteMyReview(restaurantId: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${restaurantId}/reviews/me`);
  }
}
