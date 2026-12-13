import { HttpErrorResponse } from '@angular/common/http';
import { Component, ElementRef, computed, effect, inject, signal, viewChild } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Subscription, forkJoin } from 'rxjs';

import { Borrower } from '../borrowers/borrower';
import { BorrowersService } from '../borrowers/borrowers.service';
import { Item, Problem } from '../items/item';
import { ItemsService } from '../items/items.service';
import { dueAt, dueDayRange, formatDateTime } from '../shared/dates';
import { Dashboard, Loan } from './loan';
import { LoansService } from './loans.service';

type Field = 'itemId' | 'borrowerId' | 'dueDay';

/** Maps the API's field names (PascalCase) to this form's controls. */
const FIELD_NAMES: Record<string, Field> = {
  ItemId: 'itemId',
  BorrowerId: 'borrowerId',
  DueAt: 'dueDay',
};

@Component({
  selector: 'app-loans-page',
  imports: [ReactiveFormsModule],
  templateUrl: './loans-page.html',
  styleUrl: '../shared/list-page.css',
})
export class LoansPage {
  private readonly loansService = inject(LoansService);
  private readonly itemsService = inject(ItemsService);
  private readonly borrowersService = inject(BorrowersService);
  private readonly fb = inject(FormBuilder);
  private loadRequest?: Subscription;

  protected readonly formatDateTime = formatDateTime;
  protected readonly dueDays = signal(dueDayRange(new Date()));

  protected readonly loans = signal<Loan[]>([]);
  protected readonly counts = signal<Dashboard | null>(null);
  protected readonly onlyOverdue = signal(false);
  protected readonly shownLoans = computed(() =>
    this.onlyOverdue() ? this.loans().filter((loan) => loan.overdue) : this.loans(),
  );
  protected readonly borrowers = signal<Borrower[]>([]);
  private readonly items = signal<Item[]>([]);
  protected readonly loading = signal(true);
  protected readonly loadError = signal('');

  /** Only what the API would accept: in good condition and not out already. */
  protected readonly availableItems = computed(() => {
    const out = new Set(this.loans().map((loan) => loan.itemId));
    return this.items()
      .filter((item) => item.condition === 'Good' && !out.has(item.id))
      .sort((a, b) => a.name.localeCompare(b.name) || a.assetTag.localeCompare(b.assetTag));
  });

  protected readonly saving = signal(false);
  protected readonly formError = signal('');
  protected readonly fieldErrors = signal<Partial<Record<Field, string>>>({});
  protected readonly message = signal('');

  protected readonly form = this.fb.nonNullable.group({
    itemId: ['', Validators.required],
    borrowerId: ['', Validators.required],
    dueDay: ['', Validators.required],
  });

  /** The loan whose return is being recorded. */
  protected readonly returningId = signal<number | null>(null);
  protected readonly returnNote = this.fb.nonNullable.control('');
  protected readonly returnError = signal('');
  private readonly noteInput = viewChild<ElementRef<HTMLInputElement>>('note');
  private readonly listHeading = viewChild.required<ElementRef<HTMLElement>>('listHeading');

  constructor() {
    this.load();
    // Opening a return puts the cursor in its note, ready to type or press Enter.
    effect(() => this.noteInput()?.nativeElement.focus());
  }

  protected load(): void {
    this.loadRequest?.unsubscribe();
    this.loading.set(true);
    this.dueDays.set(dueDayRange(new Date()));
    this.loadRequest = forkJoin({
      items: this.itemsService.list(),
      borrowers: this.borrowersService.list(),
      counts: this.loansService.dashboard(),
      loans: this.loansService.open(),
    }).subscribe({
      next: ({ items, borrowers, counts, loans }) => {
        this.items.set(items);
        this.borrowers.set(borrowers);
        this.counts.set(counts);
        // Due soonest first, so anything overdue is at the top.
        this.loans.set(loans.sort((a, b) => a.dueAt.localeCompare(b.dueAt)));
        this.loadError.set('');
        this.loading.set(false);
        this.dropUnavailableItem();
      },
      error: () => {
        this.loadError.set("Couldn't load loans. Check that the API is running, then try again.");
        this.loading.set(false);
      },
    });
  }

  protected checkOut(): void {
    this.formError.set('');
    this.fieldErrors.set({});
    this.message.set('');
    if (this.form.invalid) {
      this.fieldErrors.set(this.clientErrors());
      return;
    }
    const value = this.form.getRawValue();
    this.saving.set(true);
    this.loansService
      .checkOut({
        itemId: Number(value.itemId),
        borrowerId: Number(value.borrowerId),
        dueAt: dueAt(value.dueDay),
      })
      .subscribe({
        next: (loan) => {
          this.saving.set(false);
          this.message.set(
            `${loan.assetTag} is out with ${loan.borrowerName}, due ${formatDateTime(loan.dueAt)}.`,
          );
          this.form.reset();
          this.load();
        },
        error: (err: HttpErrorResponse) => {
          this.saving.set(false);
          this.showServerError(err);
          // Someone else took the item: show the list as it is now.
          if (err.status === 409) this.load();
        },
      });
  }

  protected startReturn(loan: Loan): void {
    this.returnNote.reset();
    this.returnError.set('');
    this.returningId.set(loan.id);
  }

  protected cancelReturn(): void {
    this.returningId.set(null);
    this.listHeading().nativeElement.focus();
  }

  protected confirmReturn(loan: Loan): void {
    if (this.saving()) return;
    this.saving.set(true);
    this.returnError.set('');
    this.message.set('');
    this.loansService.giveBack(loan.id, this.returnNote.value.trim() || null).subscribe({
      next: () => {
        this.saving.set(false);
        this.message.set(`${loan.assetTag} is back from ${loan.borrowerName}.`);
        this.cancelReturn();
        this.load();
      },
      error: (err: HttpErrorResponse) => {
        this.saving.set(false);
        const problem = (err.error ?? {}) as Problem;
        this.returnError.set(
          problem.errors?.['Note']?.[0] ??
            problem.detail ??
            "Couldn't record the return. Try again.",
        );
      },
    });
  }

  protected error(field: Field): string {
    return this.fieldErrors()[field] ?? '';
  }

  private clientErrors(): Partial<Record<Field, string>> {
    const errors: Partial<Record<Field, string>> = {};
    const c = this.form.controls;
    if (c.itemId.invalid) errors.itemId = 'Choose an item.';
    if (c.borrowerId.invalid) errors.borrowerId = 'Choose a borrower.';
    if (c.dueDay.invalid) errors.dueDay = 'Choose a due date.';
    return errors;
  }

  private showServerError(err: HttpErrorResponse): void {
    const problem = (err.error ?? {}) as Problem;
    const errors: Partial<Record<Field, string>> = {};
    for (const [key, messages] of Object.entries(problem.errors ?? {})) {
      const field = FIELD_NAMES[key];
      if (field) errors[field] = messages[0];
    }
    if (Object.keys(errors).length) {
      this.fieldErrors.set(errors);
    } else {
      this.formError.set(problem.detail ?? "Couldn't check the item out. Try again.");
    }
  }

  /** A chosen item that's no longer offered would stay chosen but invisible. */
  private dropUnavailableItem(): void {
    const { itemId } = this.form.controls;
    if (itemId.value && !this.availableItems().some((item) => item.id === Number(itemId.value))) {
      itemId.reset();
    }
  }
}
