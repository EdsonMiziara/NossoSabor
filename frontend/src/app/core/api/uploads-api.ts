import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { map, Observable } from 'rxjs';
import { API_URL } from './api-url';

export const MAX_IMAGE_BYTES = 5 * 1024 * 1024;
export const ACCEPTED_IMAGE_TYPES = 'image/jpeg,image/png,image/webp,image/gif';

@Injectable({ providedIn: 'root' })
export class UploadsApi {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = inject(API_URL);

  /** Envia a imagem e devolve a URL onde ela ficou salva. */
  uploadImage(file: File): Observable<string> {
    const body = new FormData();
    body.append('file', file);
    return this.http
      .post<{ url: string }>(`${this.apiUrl}/api/uploads/images`, body)
      .pipe(map((response) => response.url));
  }
}
