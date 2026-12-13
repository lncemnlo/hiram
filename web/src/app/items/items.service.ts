import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { Loan } from '../loans/loan';
import { CreateItemRequest, Item } from './item';

@Injectable({ providedIn: 'root' })
export class ItemsService {
  private readonly http = inject(HttpClient);

  list(search = ''): Observable<Item[]> {
    const params = search.trim() ? new HttpParams().set('search', search.trim()) : undefined;
    return this.http.get<Item[]>('/api/items', { params });
  }

  get(id: number): Observable<Item> {
    return this.http.get<Item>(`/api/items/${id}`);
  }

  /** Every loan of one item, newest first. */
  history(id: number): Observable<Loan[]> {
    return this.http.get<Loan[]>(`/api/items/${id}/loans`);
  }

  create(request: CreateItemRequest): Observable<Item> {
    return this.http.post<Item>('/api/items', request);
  }
}
