import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { Borrower, CreateBorrowerRequest } from './borrower';

@Injectable({ providedIn: 'root' })
export class BorrowersService {
  private readonly http = inject(HttpClient);

  list(search = ''): Observable<Borrower[]> {
    const params = search.trim() ? new HttpParams().set('search', search.trim()) : undefined;
    return this.http.get<Borrower[]>('/api/borrowers', { params });
  }

  create(request: CreateBorrowerRequest): Observable<Borrower> {
    return this.http.post<Borrower>('/api/borrowers', request);
  }
}
