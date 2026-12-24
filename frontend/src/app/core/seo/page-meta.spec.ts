import { TestBed } from '@angular/core/testing';
import { API_URL } from '../api/api-url';
import { RestaurantDetail } from '../models';
import { PageMetaStrategy } from './page-meta';

describe('PageMetaStrategy', () => {
  const content = (selector: string) =>
    document.head.querySelector(selector)?.getAttribute('content');

  function describeWithCover(coverImageUrl: string | null) {
    TestBed.configureTestingModule({
      providers: [{ provide: API_URL, useValue: 'https://api.exemplo' }],
    });
    TestBed.inject(PageMetaStrategy).describeRestaurant({
      name: 'Cobbos Café',
      summary: 'Doces e cafés.',
      slug: 'cobbos-cafe',
      coverImageUrl,
    } as RestaurantDetail);
  }

  it('descreve o restaurante para a prévia do link', () => {
    describeWithCover('https://res.cloudinary.com/casal/image/upload/v1/nossosabor/abc.png');

    expect(document.title).toBe('Cobbos Café · Nosso Sabor');
    expect(content('meta[property="og:description"]')).toBe('Doces e cafés.');
    expect(content('meta[property="og:image"]')).toBe(
      'https://res.cloudinary.com/casal/image/upload/f_jpg,q_auto,c_fill,w_1200,h_630/v1/nossosabor/abc.png',
    );
    expect(document.head.querySelector<HTMLLinkElement>('link[rel="canonical"]')?.href).toMatch(
      /\/restaurantes\/cobbos-cafe$/,
    );
  });

  it('completa o endereço das fotos guardadas na API', () => {
    describeWithCover('/seed/cobbos-cafe.jpg');

    expect(content('meta[property="og:image"]')).toBe('https://api.exemplo/seed/cobbos-cafe.jpg');
  });

  it('usa a imagem do site quando o restaurante não tem foto', () => {
    describeWithCover(null);

    expect(content('meta[property="og:image"]')).toMatch(/\/images\/previa\.jpg$/);
  });
});
