import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { Account, UserRole } from '../models';
import { API_URL } from './api-url';

@Injectable({ providedIn: 'root' })
export class AccountsApi {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = inject(API_URL);

  readonly urls = {
    list: `${this.apiUrl}/api/accounts`,
    authors: `${this.apiUrl}/api/authors`,
  };

  changeRole(id: string, role: UserRole): Observable<Account> {
    return this.http.put<Account>(`${this.urls.list}/${id}/role`, { role });
  }

  setBlocked(id: string, blocked: boolean): Observable<Account> {
    return this.http.put<Account>(`${this.urls.list}/${id}/blocked`, { blocked });
  }
}
