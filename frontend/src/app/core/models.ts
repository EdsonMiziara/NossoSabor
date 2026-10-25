/** Contratos da API (espelham os DTOs do backend). */

export interface User {
  id: string;
  email: string;
  displayName: string;
  avatarUrl: string | null;
}

export interface AuthResult {
  token: string;
  expiresAt: string;
  user: User;
}

export type PriceLevel = 1 | 2 | 3 | 4;

export interface RestaurantSummary {
  id: string;
  slug: string;
  name: string;
  summary: string;
  cuisine: string | null;
  city: string | null;
  priceLevel: PriceLevel | null;
  coverImageUrl: string | null;
  visitedOn: string | null;
  averageRating: number | null;
  reviewCount: number;
}

export interface Review {
  id: string;
  authorId: string;
  authorName: string;
  authorAvatarUrl: string | null;
  rating: number;
  food: number | null;
  service: number | null;
  ambience: number | null;
  value: number | null;
  comment: string | null;
  highlightDish: string | null;
  createdAt: string;
  updatedAt: string;
}

export interface RestaurantDetail extends Omit<RestaurantSummary, 'reviewCount'> {
  address: string | null;
  instagramUrl: string | null;
  mapsUrl: string | null;
  reviews: Review[];
  createdAt: string;
  updatedAt: string;
}

export interface PagedResult<T> {
  items: T[];
  total: number;
  page: number;
  pageSize: number;
}

export type RestaurantSort = 'recent' | 'rating' | 'name';

export interface RestaurantListQuery {
  search?: string;
  cuisine?: string;
  city?: string;
  sort?: RestaurantSort;
  page?: number;
  pageSize?: number;
}

export interface SaveRestaurantRequest {
  name: string;
  summary: string;
  cuisine: string | null;
  city: string | null;
  address: string | null;
  priceLevel: PriceLevel | null;
  coverImageUrl: string | null;
  instagramUrl: string | null;
  mapsUrl: string | null;
  visitedOn: string | null;
}

export interface SaveReviewRequest {
  rating: number;
  food: number | null;
  service: number | null;
  ambience: number | null;
  value: number | null;
  comment: string | null;
  highlightDish: string | null;
}

export interface Stats {
  restaurantCount: number;
  reviewedCount: number;
  reviewCount: number;
  averageRating: number | null;
  favoriteCuisine: string | null;
  cities: string[];
}

/** Critérios opcionais de uma avaliação, na ordem de exibição. */
export const REVIEW_CRITERIA = [
  { key: 'food', label: 'Comida', icon: 'restaurant' },
  { key: 'service', label: 'Atendimento', icon: 'room_service' },
  { key: 'ambience', label: 'Ambiente', icon: 'chair' },
  { key: 'value', label: 'Custo-benefício', icon: 'payments' },
] as const satisfies readonly {
  key: keyof Review & keyof SaveReviewRequest;
  label: string;
  icon: string;
}[];
