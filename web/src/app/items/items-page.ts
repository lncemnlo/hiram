import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';

import { CONDITION_LABELS, CreateItemRequest, Item, ItemCondition, Problem } from './item';
import { ItemsService } from './items.service';

/** Maps the API's field names (PascalCase) to this form's controls. */
const FIELD_NAMES: Record<string, keyof CreateItemRequest> = {
  AssetTag: 'assetTag',
  Name: 'name',
  Category: 'category',
  Notes: 'notes',
};

@Component({
  selector: 'app-items-page',
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './items-page.html',
  styleUrl: '../shared/list-page.css',
})
export class ItemsPage {
  private readonly itemsService = inject(ItemsService);
  private readonly fb = inject(FormBuilder);

  protected readonly conditions = Object.entries(CONDITION_LABELS) as [ItemCondition, string][];
  protected readonly conditionLabel = (c: ItemCondition) => CONDITION_LABELS[c];

  protected readonly items = signal<Item[]>([]);
  protected readonly loading = signal(true);
  protected readonly loadError = signal('');
  protected readonly search = signal('');

  protected readonly saving = signal(false);
  protected readonly formError = signal('');
  protected readonly fieldErrors = signal<Partial<Record<keyof CreateItemRequest, string>>>({});
  protected readonly lastAdded = signal('');

  protected readonly form = this.fb.nonNullable.group({
    assetTag: ['', [Validators.required, Validators.maxLength(30)]],
    name: ['', [Validators.required, Validators.maxLength(80)]],
    category: ['', [Validators.required, Validators.maxLength(40)]],
    condition: ['Good' as ItemCondition],
    notes: [''],
  });

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.itemsService.list(this.search()).subscribe({
      next: (items) => {
        this.items.set(items);
        this.loadError.set('');
        this.loading.set(false);
      },
      error: () => {
        this.loadError.set("Couldn't load items. Check that the API is running, then try again.");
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
      this.form.markAllAsTouched();
      this.fieldErrors.set(this.clientErrors());
      return;
    }
    const value = this.form.getRawValue();
    this.saving.set(true);
    this.itemsService.create({ ...value, notes: value.notes.trim() || null }).subscribe({
      next: (item) => {
        this.saving.set(false);
        this.lastAdded.set(`Added ${item.name} (${item.assetTag}).`);
        this.form.reset({ condition: 'Good' });
        this.load();
      },
      error: (err: HttpErrorResponse) => {
        this.saving.set(false);
        this.showServerError(err);
      },
    });
  }

  protected error(field: keyof CreateItemRequest): string {
    return this.fieldErrors()[field] ?? '';
  }

  private clientErrors(): Partial<Record<keyof CreateItemRequest, string>> {
    const errors: Partial<Record<keyof CreateItemRequest, string>> = {};
    const c = this.form.controls;
    if (c.assetTag.invalid) errors.assetTag = 'Enter an asset tag, like PROJ-001.';
    if (c.name.invalid) errors.name = "Enter the item's name.";
    if (c.category.invalid) errors.category = 'Choose a category.';
    return errors;
  }

  private showServerError(err: HttpErrorResponse): void {
    const problem = (err.error ?? {}) as Problem;
    if (err.status === 400 && problem.errors) {
      const errors: Partial<Record<keyof CreateItemRequest, string>> = {};
      for (const [key, messages] of Object.entries(problem.errors)) {
        const field = FIELD_NAMES[key];
        if (field) errors[field] = messages[0];
      }
      this.fieldErrors.set(errors);
      return;
    }
    if (err.status === 409) {
      this.fieldErrors.set({ assetTag: problem.detail ?? 'That asset tag is already used.' });
      return;
    }
    this.formError.set(problem.detail ?? "Couldn't save the item. Try again.");
  }
}
