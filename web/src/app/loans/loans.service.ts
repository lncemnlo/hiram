import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { CheckOutRequest, Dashboard, Loan } from './loan';

@Injectable({ providedIn: 'root' })
export class LoansService {
  private readonly http = inject(HttpClient);

  dashboard(): Observable<Dashboard> {
    return this.http.get<Dashboard>('/api/dashboard');
  }

  /** Every loan still out. */
  open(): Observable<Loan[]> {
    return this.http.get<Loan[]>('/api/loans', { params: { open: true } });
  }

  checkOut(request: CheckOutRequest): Observable<Loan> {
    return this.http.post<Loan>('/api/loans', request);
  }

  giveBack(id: number, note: string | null): Observable<Loan> {
    return this.http.post<Loan>(`/api/loans/${id}/return`, { note });
  }
}
