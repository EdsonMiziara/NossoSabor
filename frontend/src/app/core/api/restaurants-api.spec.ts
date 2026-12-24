import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { RestaurantSummary } from '../models';
import { API_URL } from './api-url';
import { RestaurantsApi } from './restaurants-api';

describe('RestaurantsApi', () => {
  it('percorre todas as páginas da lista', () => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: API_URL, useValue: 'http://api' },
      ],
    });
    const http = TestBed.inject(HttpTestingController);
    const respond = (page: number, slug: string) =>
      http
        .expectOne(
          (r) => r.params.get('page') === String(page) && r.params.get('pageSize') === '50',
        )
        .flush({ items: [{ slug }], total: 51, page, pageSize: 50 });

    let all: RestaurantSummary[] = [];
    TestBed.inject(RestaurantsApi)
      .listAll()
      .subscribe((restaurants) => (all = restaurants));
    respond(1, 'primeiro');
    respond(2, 'ultimo');

    expect(all.map((r) => r.slug)).toEqual(['primeiro', 'ultimo']);
    http.verify();
  });
});
