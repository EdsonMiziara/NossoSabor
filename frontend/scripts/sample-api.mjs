// API de exemplo, só com as leituras públicas. O build de teste e os testes no navegador
// usam estes dados, para não dependerem da API de verdade.
import { createServer } from 'node:http';

const PORT = 4310;
export const SAMPLE_API_URL = `http://localhost:${PORT}`;

const review = (author, rating, details = {}) => ({
  id: `avaliacao-${author.toLowerCase()}`,
  authorId: `autor-${author.toLowerCase()}`,
  authorName: author,
  authorAvatarUrl: null,
  authorTitle: author === 'Ana' ? 'Fã de sobremesas' : null,
  rating,
  food: null,
  service: null,
  ambience: null,
  value: null,
  comment: null,
  highlightDish: null,
  createdAt: '2026-10-02T12:00:00Z',
  updatedAt: '2026-10-02T12:00:00Z',
  ...details,
});

export const sampleRestaurants = [
  {
    id: '11111111-1111-1111-1111-111111111111',
    slug: 'cafe-de-exemplo',
    name: 'Café de Exemplo',
    summary: 'Doces, cafés e um ambiente aconchegante para uma pausa sem pressa.',
    cuisine: 'Cafeteria',
    city: 'Uberaba',
    address: 'Rua de Exemplo, 10',
    priceLevel: 2,
    coverImageUrl: 'https://res.cloudinary.com/exemplo/image/upload/v1/nossosabor/cafe.jpg',
    instagramUrl: 'https://instagram.com/exemplo',
    mapsUrl: 'https://maps.google.com/?q=-19.7472,-47.9392',
    visitedOn: '2026-10-01',
    visitType: 'inPerson',
    addedByName: 'Ana',
    jointReview: 'Virou o nosso café de domingo.',
    latitude: -19.7472,
    longitude: -47.9392,
    averageRating: 4.3,
    reviews: [
      review('Ana', 4.5, {
        food: 5,
        service: 4,
        ambience: 4.5,
        value: 4,
        comment: 'O bolo de cenoura parece o da minha avó.\nO café chega quente e sem demora.',
        highlightDish: 'Bolo de cenoura',
      }),
      review('Beto', 4, { food: 4, service: 4, ambience: 4, value: 3.5, comment: 'Gostei muito.' }),
    ],
  },
  {
    id: '22222222-2222-2222-2222-222222222222',
    slug: 'lanche-de-exemplo',
    name: 'Lanche de Exemplo',
    summary: 'Hambúrguer fino, bem tostado, com batata crocante.',
    cuisine: 'Hamburgueria',
    city: 'Uberaba',
    address: null,
    priceLevel: 1,
    coverImageUrl: '/seed/lanche.jpg',
    instagramUrl: null,
    mapsUrl: null,
    visitedOn: '2026-09-12',
    visitType: 'delivery',
    addedByName: 'Beto',
    jointReview: null,
    latitude: -19.752,
    longitude: -47.931,
    averageRating: 3.5,
    reviews: [review('Ana', 3.5, { comment: 'Bom para matar a fome.' })],
  },
  {
    id: '33333333-3333-3333-3333-333333333333',
    slug: 'festa-de-exemplo',
    name: 'Festa de Exemplo',
    summary: 'Salgados, tortas e bolos para levar.',
    cuisine: null,
    city: null,
    address: null,
    priceLevel: null,
    coverImageUrl: null,
    instagramUrl: null,
    mapsUrl: null,
    visitedOn: null,
    visitType: null,
    addedByName: null,
    jointReview: null,
    latitude: null,
    longitude: null,
    averageRating: null,
    reviews: [],
  },
].map((restaurant) => ({
  ...restaurant,
  createdAt: '2026-10-02T12:00:00Z',
  updatedAt: '2026-10-02T12:00:00Z',
}));

const summaries = sampleRestaurants.map(
  ({ reviews, visitType, addedByName, jointReview, ...summary }) => ({
    ...summary,
    reviewCount: reviews.length,
  }),
);

const stats = {
  restaurantCount: 3,
  reviewedCount: 2,
  reviewCount: 3,
  averageRating: 3.9,
  favoriteCuisine: 'Cafeteria',
  cities: ['Uberaba'],
};

const authors = [
  {
    id: 'autor-ana',
    displayName: 'Ana',
    avatarUrl: 'https://res.cloudinary.com/exemplo/image/upload/v1/nossosabor/ana.jpg',
    title: 'Fã de sobremesas',
    bio: 'Começo a refeição pela sobremesa sempre que me deixam.',
    favoriteCuisine: 'Mineira',
    favoriteDish: 'Pudim',
    instagramUrl: 'https://instagram.com/exemplo',
  },
  {
    id: 'autor-beto',
    displayName: 'Beto',
    avatarUrl: null,
    title: null,
    bio: null,
    favoriteCuisine: null,
    favoriteDish: null,
    instagramUrl: null,
  },
];

/** Responde a uma leitura da API; undefined é 404. */
export function sampleResponse({ pathname, searchParams }) {
  if (pathname === '/api/stats') return stats;
  if (pathname === '/api/authors') return authors;
  if (pathname === '/api/restaurants/cuisines') return ['Cafeteria', 'Hamburgueria'];
  if (pathname === '/api/restaurants') {
    const search = searchParams.get('search')?.toLowerCase() ?? '';
    const cuisine = searchParams.get('cuisine');
    const items = summaries.filter(
      (r) => r.name.toLowerCase().includes(search) && (!cuisine || r.cuisine === cuisine),
    );
    const pageSize = Number(searchParams.get('pageSize') ?? 12);
    return { items: items.slice(0, pageSize), total: items.length, page: 1, pageSize };
  }
  return sampleRestaurants.find(({ slug }) => pathname === `/api/restaurants/${slug}`);
}

/** Liga a API de exemplo e devolve a função que a desliga. */
export async function startSampleApi() {
  const server = createServer((request, response) => {
    const body = sampleResponse(new URL(request.url, SAMPLE_API_URL));
    response.writeHead(body ? 200 : 404, { 'Content-Type': 'application/json' });
    response.end(JSON.stringify(body ?? { title: 'Não encontrado.' }));
  });
  await new Promise((resolve, reject) => {
    server.once('error', reject).listen(PORT, resolve);
  });
  return () => server.close();
}
