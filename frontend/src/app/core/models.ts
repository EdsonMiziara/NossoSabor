/** Contratos da API (espelham os DTOs do backend). */

export type UserRole = 'member' | 'moderator' | 'admin' | 'superAdmin';

/** O que cada pessoa conta sobre ela. */
export interface Profile {
  displayName: string;
  avatarUrl: string | null;
  title: string | null;
  bio: string | null;
  favoriteCuisine: string | null;
  favoriteDish: string | null;
  instagramUrl: string | null;
}

export interface User extends Profile {
  id: string;
  email: string;
  emailConfirmed: boolean;
  role: UserRole;
}

export interface EmailConfirmation {
  /** Era uma troca de e-mail: o login agora é com o endereço novo. */
  emailChanged: boolean;
}

/** Perfil público de quem publica no site. */
export interface Author extends Profile {
  id: string;
}

/** Uma conta na tela de permissões. */
export interface Account {
  id: string;
  email: string;
  emailConfirmed: boolean;
  displayName: string;
  role: UserRole;
  isBlocked: boolean;
  createdAt: string;
}

/** O papel superAdmin não aparece aqui porque só a configuração da API define quem é. */
export const ASSIGNABLE_ROLES = [
  { role: 'member', label: 'Usuário', text: 'Entra no site e edita a própria conta.' },
  {
    role: 'moderator',
    label: 'Moderador',
    text: 'Cadastra e edita restaurantes e envia fotos. Não exclui nem dá nota.',
  },
  {
    role: 'admin',
    label: 'Admin',
    text: 'Faz o que o moderador faz, exclui restaurantes e publica avaliações.',
  },
] as const satisfies readonly { role: UserRole; label: string; text: string }[];

export function roleLabel(role: UserRole): string {
  return ASSIGNABLE_ROLES.find((r) => r.role === role)?.label ?? 'Superadmin';
}

export interface AuthResult {
  token: string;
  expiresAt: string;
  user: User;
}

/** Os dois juntos ou nenhum. */
export interface Coordinates {
  latitude: number | null;
  longitude: number | null;
}

export type PriceLevel = 1 | 2 | 3 | 4;

/** Vale para o restaurante, porque os autores sempre vão ou pedem juntos. */
export type VisitType = 'inPerson' | 'delivery';

export interface RestaurantSummary extends Coordinates {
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
  authorTitle: string | null;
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
  visitType: VisitType | null;
  addedByName: string | null;
  /** O que os autores escreveram juntos. Não tem nota. */
  jointReview: string | null;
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

export interface SaveRestaurantRequest extends Coordinates {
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
  visitType: VisitType | null;
  /** Assume um restaurante que ainda não tem quem adicionou. */
  addedByMe: boolean;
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

/** Como os autores provaram a comida. */
export const VISIT_TYPES = [
  { value: 'inPerson', label: 'Visitado', icon: 'storefront', dateLabel: 'Visitamos em' },
  { value: 'delivery', label: 'Delivery', icon: 'delivery_dining', dateLabel: 'Pedimos em' },
] as const satisfies readonly {
  value: VisitType;
  label: string;
  icon: string;
  dateLabel: string;
}[];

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

/** O que cada nota quer dizer, da maior para a menor. */
export const RATING_SCALE = [
  {
    from: 5,
    range: '5',
    label: 'Inesquecível',
    text: 'Voltaríamos amanhã e levaríamos os amigos.',
  },
  { from: 4, range: '4 e 4,5', label: 'Muito bom', text: 'Recomendamos sem pensar duas vezes.' },
  {
    from: 3,
    range: '3 e 3,5',
    label: 'Bom',
    text: 'Valeu a visita, com um detalhe ou outro a melhorar.',
  },
  { from: 2, range: '2 e 2,5', label: 'Regular', text: 'Teve pontos bons, mas esperávamos mais.' },
  {
    from: 0.5,
    range: '0,5 a 1,5',
    label: 'Não voltaríamos',
    text: 'A experiência não funcionou para nós.',
  },
] as const;

/** Faixa da escala em que a nota (ou a média) cai. */
export function ratingLevel(rating: number): (typeof RATING_SCALE)[number] {
  return RATING_SCALE.find(({ from }) => rating >= from) ?? RATING_SCALE[RATING_SCALE.length - 1];
}
