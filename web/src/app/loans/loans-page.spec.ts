import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';

import { Borrower } from '../borrowers/borrower';
import { Item } from '../items/item';
import { Loan } from './loan';
import { LoansPage } from './loans-page';

const item = (id: number, changes: Partial<Item> = {}): Item => ({
  id,
  assetTag: `PROJ-00${id}`,
  name: 'Epson projector',
  category: 'Projectors',
  condition: 'Good',
  notes: null,
  archived: false,
  createdAt: '2026-12-01T00:00:00Z',
  ...changes,
});

const maria: Borrower = {
  id: 7,
  name: 'Maria Santos',
  department: 'Science',
  contact: null,
  archived: false,
  createdAt: '2026-12-01T00:00:00Z',
};

const loan = (id: number, changes: Partial<Loan> = {}): Loan => ({
  id,
  itemId: id,
  assetTag: `PROJ-00${id}`,
  itemName: 'Epson projector',
  borrowerId: maria.id,
  borrowerName: maria.name,
  department: maria.department,
  checkedOutAt: '2026-12-10T01:00:00Z',
  dueAt: '2026-12-15T09:00:00Z',
  returnedAt: null,
  returnNote: null,
  overdue: false,
  ...changes,
});

describe('LoansPage', () => {
  let fixture: ComponentFixture<LoansPage>;
  let http: HttpTestingController;
  let el: HTMLElement;

  async function render(): Promise<void> {
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  }

  async function load(items: Item[], loans: Loan[]): Promise<void> {
    http.expectOne('/api/items').flush(items);
    http.expectOne('/api/borrowers').flush([maria]);
    http.expectOne('/api/dashboard').flush({
      available: items.length - loans.length,
      out: loans.length,
      overdue: loans.filter((l) => l.overdue).length,
    });
    http.expectOne('/api/loans?open=true').flush(loans);
    await render();
  }

  function choose(id: string, value: string): void {
    const input = el.querySelector<HTMLInputElement | HTMLSelectElement>(`#${id}`)!;
    input.value = value;
    input.dispatchEvent(new Event(input.tagName === 'SELECT' ? 'change' : 'input'));
  }

  function submit(selector: string): void {
    el.querySelector<HTMLFormElement>(selector)!.dispatchEvent(
      new Event('submit', { cancelable: true }),
    );
  }

  function click(label: string): void {
    [...el.querySelectorAll('button')]
      .find((b) => (b.getAttribute('aria-label') ?? b.textContent!.trim()) === label)!
      .click();
  }

  const itemOptions = () =>
    [...el.querySelectorAll<HTMLOptionElement>('#itemId option')].slice(1).map((o) => o.value);

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [LoansPage],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(LoansPage);
    document.body.append(fixture.nativeElement); // focus only works on the page
    el = fixture.nativeElement;
  });

  afterEach(() => {
    http.verify();
    el.remove();
  });

  it('lists what is out, due soonest first, and says which is overdue', async () => {
    await load(
      [item(1), item(2)],
      [loan(1), loan(2, { dueAt: '2026-12-11T09:00:00Z', overdue: true })],
    );

    const rows = [...el.querySelectorAll('tbody tr')].map((r) => r.textContent!);
    expect(rows[0]).toContain('PROJ-002');
    expect(rows[0]).toMatch(/Dec 11, 2026, 5:00\sPM/);
    expect(rows[0]).toContain('Overdue');
    expect(rows[1]).toContain('Maria Santos');
    expect(rows[1]).not.toContain('Overdue');
  });

  it('counts what is available, out and overdue, and updates after a return', async () => {
    const tiles = () => [...el.querySelectorAll('.tiles dd')].map((dd) => dd.textContent);
    await load([item(1), item(2), item(3)], [loan(1), loan(2, { overdue: true })]);
    expect(tiles()).toEqual(['1', '2', '1']);

    click('Return PROJ-002');
    await render();
    submit('.return-row form');
    http.expectOne('/api/loans/2/return').flush(loan(2));
    await load([item(1), item(2), item(3)], [loan(1)]);
    expect(tiles()).toEqual(['2', '1', '0']);
  });

  it('can show only what is overdue', async () => {
    await load([item(1), item(2)], [loan(1), loan(2, { overdue: true })]);
    el.querySelector<HTMLInputElement>('.check input')!.click();
    await render();
    expect(el.querySelectorAll('tbody tr').length).toBe(1);
    expect(el.querySelector('tbody tr')?.textContent).toContain('PROJ-002');

    click('Return PROJ-002');
    await render();
    submit('.return-row form');
    http.expectOne('/api/loans/2/return').flush(loan(2));
    await load([item(1), item(2)], [loan(1)]);
    expect(el.querySelector('.empty')?.textContent).toContain('Nothing is overdue.');
  });

  it('only offers items that can go out', async () => {
    await load([item(1), item(2), item(3, { condition: 'NeedsRepair' })], [loan(1)]);
    expect(itemOptions()).toEqual(['2']);
  });

  it('asks for all three fields without calling the API', async () => {
    await load([item(1)], []);
    submit('form.add');
    await render();

    expect(el.querySelector('#itemId-msg')?.textContent).toContain('Choose an item.');
    expect(el.querySelector('#borrowerId-msg')?.textContent).toContain('Choose a borrower.');
    expect(el.querySelector('#dueDay-msg')?.textContent).toContain('Choose a due date.');
  });

  it('checks an item out until 5 PM that day, then shows it in the list', async () => {
    await load([item(1)], []);
    expect(el.textContent).toContain('Everything is in.');
    choose('itemId', '1');
    choose('borrowerId', '7');
    choose('dueDay', '2026-12-15');
    submit('form.add');

    const post = http.expectOne((r) => r.method === 'POST');
    expect(post.request.url).toBe('/api/loans');
    expect(post.request.body).toEqual({
      itemId: 1,
      borrowerId: 7,
      dueAt: '2026-12-15T17:00:00+08:00',
    });
    post.flush(loan(1));
    await load([item(1)], [loan(1)]);

    expect(el.querySelector('[role=status]')?.textContent).toMatch(
      /PROJ-001 is out with Maria Santos, due Dec 15, 2026, 5:00\sPM\./,
    );
    expect(itemOptions()).toEqual([]);
    expect(el.querySelector<HTMLInputElement>('#dueDay')!.value).toBe('');
  });

  it('explains when someone else just took the item, and stops offering it', async () => {
    await load([item(1)], []);
    choose('itemId', '1');
    choose('borrowerId', '7');
    choose('dueDay', '2026-12-15');
    submit('form.add');
    http
      .expectOne((r) => r.method === 'POST')
      .flush(
        { detail: 'PROJ-001 is already out with Ben Cruz.' },
        { status: 409, statusText: 'Conflict' },
      );
    await load([item(1)], [loan(1)]);

    expect(el.querySelector('[role=alert]')?.textContent).toContain('already out with Ben Cruz');
    expect(el.querySelector<HTMLSelectElement>('#itemId')!.value).toBe('');
    expect(el.querySelector<HTMLSelectElement>('#borrowerId')!.value).toBe('7');
  });

  it("shows the API's message under the due date", async () => {
    await load([item(1)], []);
    choose('itemId', '1');
    choose('borrowerId', '7');
    choose('dueDay', '2020-01-01');
    submit('form.add');
    http
      .expectOne((r) => r.method === 'POST')
      .flush(
        { errors: { DueAt: ['Choose a due date in the future.'] } },
        { status: 400, statusText: 'Bad Request' },
      );
    await render();

    expect(el.querySelector('#dueDay-msg')?.textContent).toContain('in the future');
    expect(el.querySelector('#dueDay')?.getAttribute('aria-invalid')).toBe('true');
  });

  it('records a return with a note', async () => {
    await load([item(1)], [loan(1)]);
    click('Return PROJ-001');
    await render();
    expect(document.activeElement?.id).toBe('note-1');

    choose('note-1', ' Remote missing ');
    submit('.return-row form');
    const post = http.expectOne('/api/loans/1/return');
    expect(post.request.body).toEqual({ note: 'Remote missing' });
    post.flush(loan(1, { returnedAt: '2026-12-13T01:00:00Z' }));
    await load([item(1)], []);

    expect(el.querySelector('[role=status]')?.textContent).toContain(
      'PROJ-001 is back from Maria Santos.',
    );
    expect(itemOptions()).toEqual(['1']);
    expect(document.activeElement?.textContent).toContain('Out now');
  });

  it('keeps the note when the return could not be saved', async () => {
    await load([item(1)], [loan(1)]);
    click('Return PROJ-001');
    await render();
    choose('note-1', 'Lens scratched');
    submit('.return-row form');
    http.expectOne('/api/loans/1/return').flush(null, { status: 500, statusText: 'Oops' });
    await render();

    expect(el.querySelector('.return-row')?.textContent).toContain("Couldn't record the return.");
    expect(el.querySelector<HTMLInputElement>('#note-1')!.value).toBe('Lens scratched');
  });

  it('offers a retry when loading fails', async () => {
    http.expectOne('/api/items').flush([]);
    http.expectOne('/api/borrowers').flush([]);
    http.expectOne('/api/dashboard').flush({ available: 0, out: 0, overdue: 0 });
    http.expectOne('/api/loans?open=true').flush(null, { status: 500, statusText: 'Oops' });
    await render();
    expect(el.textContent).toContain("Couldn't load loans.");
    expect(el.textContent).not.toContain('Everything is in.');

    click('Retry');
    await load([], []);
    expect(el.textContent).toContain('Everything is in.');
  });
});
