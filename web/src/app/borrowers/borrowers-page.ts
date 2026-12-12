import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Subscription } from 'rxjs';

import { Problem } from '../items/item';
import { Borrower, CreateBorrowerRequest } from './borrower';
import { BorrowersService } from './borrowers.service';

type Field = keyof CreateBorrowerRequest;

/** Maps the API's field names (PascalCase) to this form's controls. */
const FIELD_NAMES: Record<string, Field> = {
  Name: 'name',
  Department: 'department',
  Contact: 'contact',
};

@Component({
  selector: 'app-borrowers-page',
  imports: [ReactiveFormsModule],
  templateUrl: './borrowers-page.html',
  styleUrl: '../shared/list-page.css',
})
export class BorrowersPage {
  private readonly borrowersService = inject(BorrowersService);
  private readonly fb = inject(FormBuilder);
  private loadRequest?: Subscription;

  protected readonly borrowers = signal<Borrower[]>([]);
  protected readonly loading = signal(true);
  protected readonly loadError = signal('');
  protected readonly search = signal('');

  protected readonly saving = signal(false);
  protected readonly formError = signal('');
  protected readonly fieldErrors = signal<Partial<Record<Field, string>>>({});
  protected readonly lastAdded = signal('');

  // /\S/ also refuses a value that is only spaces, like the API does.
  protected readonly form = this.fb.nonNullable.group({
    name: ['', [Validators.required, Validators.pattern(/\S/)]],
    department: ['', [Validators.required, Validators.pattern(/\S/)]],
    contact: [''],
  });

  constructor() {
    this.load();
  }

  protected load(): void {
    // Drop the previous search, so a slow answer can't replace a newer one.
    this.loadRequest?.unsubscribe();
    this.loading.set(true);
    this.loadRequest = this.borrowersService.list(this.search()).subscribe({
      next: (borrowers) => {
        this.borrowers.set(borrowers);
        this.loadError.set('');
        this.loading.set(false);
      },
      error: () => {
        this.loadError.set(
          "Couldn't load borrowers. Check that the API is running, then try again.",
        );
        this.loading.set(false);
      },
    });
  }

  protected onSearch(value: string): void {
    this.search.set(value);
    this.load();
  }

  protected submit(): void {
    this.formError.set('');
    this.fieldErrors.set({});
    this.lastAdded.set('');
    if (this.form.invalid) {
      this.fieldErrors.set(this.clientErrors());
      return;
    }
    const value = this.form.getRawValue();
    this.saving.set(true);
    this.borrowersService.create({ ...value, contact: value.contact.trim() || null }).subscribe({
      next: (borrower) => {
        this.saving.set(false);
        this.lastAdded.set(`Added ${borrower.name} (${borrower.department}).`);
        this.form.reset();
        this.load();
      },
      error: (err: HttpErrorResponse) => {
        this.saving.set(false);
        this.showServerError(err);
      },
    });
  }

  protected error(field: Field): string {
    return this.fieldErrors()[field] ?? '';
  }

  private clientErrors(): Partial<Record<Field, string>> {
    const errors: Partial<Record<Field, string>> = {};
    const c = this.form.controls;
    if (c.name.invalid) errors.name = "Enter the borrower's name.";
    if (c.department.invalid) errors.department = 'Enter a department, like Science or IT.';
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
      this.formError.set(problem.detail ?? "Couldn't save the borrower. Try again.");
    }
  }
}
