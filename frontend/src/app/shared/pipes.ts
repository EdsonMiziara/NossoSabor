import { inject, Pipe, PipeTransform } from '@angular/core';
import { API_URL } from '../core/api/api-url';
import { PriceLevel, ratingLevel } from '../core/models';

/** Resolve URLs relativas da API (ex.: "/uploads/x.jpg") para absolutas. */
@Pipe({ name: 'imageUrl' })
export class ImageUrlPipe implements PipeTransform {
  private readonly apiUrl = inject(API_URL);

  transform(url: string | null | undefined): string | null {
    if (!url) return null;
    return /^https?:\/\//i.test(url) ? url : `${this.apiUrl}${url}`;
  }
}

/** 2 → "$$" */
@Pipe({ name: 'priceLevel' })
export class PriceLevelPipe implements PipeTransform {
  transform(level: PriceLevel | null | undefined): string {
    return level ? '$'.repeat(level) : '';
  }
}

/** 4.5 → "4,5" */
@Pipe({ name: 'rating' })
export class RatingPipe implements PipeTransform {
  transform(value: number | null | undefined): string {
    return value == null
      ? '–'
      : value.toLocaleString('pt-BR', { minimumFractionDigits: 1, maximumFractionDigits: 1 });
  }
}

/** 4.5 → "Muito bom" */
@Pipe({ name: 'ratingLabel' })
export class RatingLabelPipe implements PipeTransform {
  transform(value: number): string {
    return ratingLevel(value).label;
  }
}
