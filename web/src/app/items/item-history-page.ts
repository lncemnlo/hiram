import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';

import { Loan } from '../loans/loan';
import { formatDateTime } from '../shared/dates';
import { CONDITION_LABELS, Item, Problem } from './item';
import { ItemsService } from './items.service';

@Component({
  selector: 'app-item-history-page',
  imports: [RouterLink],
  templateUrl: './item-history-page.html',
  styleUrl: '../shared/list-page.css',
})
export class ItemHistoryPage {
  private readonly itemsService = inject(ItemsService);
  private readonly id = Number(inject(ActivatedRoute).snapshot.paramMap.get('id'));

  protected readonly formatDateTime = formatDateTime;
  protected readonly conditionLabels = CONDITION_LABELS;

  protected readonly item = signal<Item | null>(null);
  protected readonly loans = signal<Loan[]>([]);
  protected readonly notFound = signal('');
  protected readonly loadError = signal('');

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loadError.set('');
    forkJoin({
      item: this.itemsService.get(this.id),
      loans: this.itemsService.history(this.id),
    }).subscribe({
      next: ({ item, loans }) => {
        this.item.set(item);
        this.loans.set(loans);
      },
      error: (err: HttpErrorResponse) => {
        if (err.status === 404) {
          this.notFound.set((err.error as Problem | null)?.detail ?? 'It may have been removed.');
        } else {
          this.loadError.set(
            "Couldn't load this item. Check that the API is running, then try again.",
          );
        }
      },
    });
  }

  protected returnedLate(loan: Loan): boolean {
    return loan.returnedAt !== null && Date.parse(loan.returnedAt) > Date.parse(loan.dueAt);
  }
}
