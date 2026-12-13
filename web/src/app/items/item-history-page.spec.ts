import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';

import { routes } from '../app.routes';
import { Loan } from '../loans/loan';
import { Item } from './item';

const projector: Item = {
  id: 4,
  assetTag: 'PROJ-004',
  name: 'Epson projector',
  category: 'Projectors',
  condition: 'Good',
  notes: null,
  archived: false,
  createdAt: '2026-12-01T00:00:00Z',
};

const loan = (id: number, changes: Partial<Loan>): Loan => ({
  id,
  itemId: 4,
  assetTag: 'PROJ-004',
  itemName: 'Epson projector',
  borrowerId: 7,
  borrowerName: 'Maria Santos',
  department: 'Science',
  checkedOutAt: '2026-12-01T01:00:00Z',
  dueAt: '2026-12-05T09:00:00Z',
  returnedAt: null,
  returnNote: null,
  overdue: false,
  ...changes,
});

describe('ItemHistoryPage', () => {
  let http: HttpTestingController;
  let harness: RouterTestingHarness;
  let el: HTMLElement;

  beforeEach(async () => {
    TestBed.configureTestingModule({
      providers: [provideRouter(routes), provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
    harness = await RouterTestingHarness.create('/items/4');
    el = harness.routeNativeElement!;
  });

  afterEach(() => http.verify());

  function answer(item: Item, loans: Loan[]): void {
    http.expectOne('/api/items/4').flush(item);
    http.expectOne('/api/items/4/loans').flush(loans);
    harness.detectChanges();
  }

  it('shows who had the item, when it came back and in what state', () => {
    answer(projector, [
      loan(3, { borrowerName: 'Ben Cruz', overdue: true }),
      loan(2, { returnedAt: '2026-12-06T01:00:00Z', returnNote: 'Remote missing' }),
      loan(1, { returnedAt: '2026-12-04T01:00:00Z' }),
    ]);

    expect(el.querySelector('h2')?.textContent).toBe('Epson projector');
    const rows = [...el.querySelectorAll('tbody tr')].map((r) => r.textContent!);
    expect(rows[0]).toContain('Ben Cruz');
    expect(rows[0]).toContain('Still out, due Dec 5, 2026');
    expect(rows[0]).toContain('Overdue');
    expect(rows[1]).toContain('Late, was due Dec 5, 2026');
    expect(rows[1]).toContain('Remote missing');
    expect(rows[2]).toContain('Dec 4, 2026');
    expect(rows[2]).not.toContain('Late');
  });

  it('says when the item was never borrowed', () => {
    answer({ ...projector, archived: true }, []);
    expect(el.textContent).toContain('Never borrowed.');
    expect(el.textContent).toContain('Archived');
  });

  it('explains when the item does not exist', () => {
    const missing = { status: 404, statusText: 'Not Found' };
    http.expectOne('/api/items/4').flush({ detail: 'It may have been removed.' }, missing);
    expect(http.expectOne('/api/items/4/loans').cancelled).toBe(true);
    harness.detectChanges();
    expect(el.textContent).toContain('Item not found.');
    expect(el.textContent).toContain('It may have been removed.');
    expect(el.querySelector('a')?.getAttribute('href')).toBe('/');
  });

  it('can retry after the API was down', () => {
    http.expectOne('/api/items/4').flush(null, { status: 500, statusText: 'Oops' });
    expect(http.expectOne('/api/items/4/loans').cancelled).toBe(true);
    harness.detectChanges();
    expect(el.querySelector('[role=alert]')?.textContent).toContain("Couldn't load this item.");

    el.querySelector('button')!.click();
    answer(projector, []);
    expect(el.textContent).toContain('Never borrowed.');
    expect(el.querySelector('[role=alert]')).toBeNull();
  });
});
