import { AbstractControl, ValidationErrors } from '@angular/forms';
import { Coordinates } from '../../../core/models';

const PATTERN = /^\(?\s*(-?\d{1,2}(?:\.\d+)?)\s*,\s*(-?\d{1,3}(?:\.\d+)?)\s*\)?$/;

/** Lê "latitude, longitude", como o Google Maps copia. Devolve null se o texto não for isso. */
export function parseCoordinates(text: string): Coordinates | null {
  const match = PATTERN.exec(text.trim());
  if (!match) return null;

  const [latitude, longitude] = [Number(match[1]), Number(match[2])];
  return Math.abs(latitude) <= 90 && Math.abs(longitude) <= 180 ? { latitude, longitude } : null;
}

export function formatCoordinates({ latitude, longitude }: Coordinates): string {
  return latitude === null || longitude === null ? '' : `${latitude}, ${longitude}`;
}

export function coordinatesValidator({ value }: AbstractControl<string>): ValidationErrors | null {
  return !value.trim() || parseCoordinates(value) ? null : { coordinates: true };
}
