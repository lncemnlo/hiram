import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { CreateItemRequest, Item } from './item';

@Injectable({ providedIn: 'root' })
export class ItemsService {
  private readonly http = inject(HttpClient);

  list(search = ''): Observable<Item[]> {
    const params = search.trim() ? new HttpParams().set('search', search.trim()) : undefined;
    return this.http.get<Item[]>('/api/items', { params });
  }

  create(request: CreateItemRequest): Observable<Item> {
    return this.http.post<Item>('/api/items', request);
  }
}
