import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';

import { Borrower } from './borrower';
import { BorrowersPage } from './borrowers-page';

const maria: Borrower = {
  id: 1,
  name: 'Maria Santos',
  department: 'Science',
  contact: null,
  archived: false,
  createdAt: '2026-12-12T00:00:00Z',
};

describe('BorrowersPage', () => {
  let fixture: ComponentFixture<BorrowersPage>;
  let http: HttpTestingController;
  let el: HTMLElement;

  async function render(): Promise<void> {
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  }

  function type(selector: string, value: string): void {
    const input = el.querySelector<HTMLInputElement>(selector)!;
    input.value = value;
    input.dispatchEvent(new Event('input'));
  }

  function submit(): void {
    el.querySelector<HTMLFormElement>('form')!.dispatchEvent(new Event('submit'));
  }

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [BorrowersPage],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(BorrowersPage);
    el = fixture.nativeElement;
  });

  afterEach(() => http.verify());

  it('lists borrowers with their department', async () => {
    http.expectOne('/api/borrowers').flush([maria]);
    await render();

    const row = el.querySelector('tbody tr')!;
    expect(row.textContent).toContain('Maria Santos');
    expect(row.textContent).toContain('Science');
    expect(row.textContent).toContain('Not given');
  });

  it('asks for a name and department without calling the API', async () => {
    http.expectOne('/api/borrowers').flush([]);
    await render();
    expect(el.textContent).toContain('No borrowers yet.');

    type('#name', '   ');
    submit();
    await render();

    expect(el.querySelector('#name-msg')?.textContent).toContain("Enter the borrower's name.");
    expect(el.querySelector('#department-msg')?.textContent).toContain('Enter a department');
    http.expectNone((r) => r.method === 'POST');
  });

  it('adds a borrower, confirms it and reloads the list', async () => {
    http.expectOne('/api/borrowers').flush([]);
    await render();

    type('#name', 'Maria Santos');
    type('#department', 'Science');
    type('#contact', '  ');
    submit();

    const post = http.expectOne((r) => r.method === 'POST');
    expect(post.request.body).toEqual({
      name: 'Maria Santos',
      department: 'Science',
      contact: null,
    });
    post.flush(maria);
    http.expectOne('/api/borrowers').flush([maria]);
    await render();

    expect(el.textContent).toContain('Added Maria Santos (Science).');
    expect(el.querySelector<HTMLInputElement>('#name')!.value).toBe('');
  });

  it("shows the API's message under the right field", async () => {
    http.expectOne('/api/borrowers').flush([]);
    await render();

    type('#name', 'Maria Santos');
    type('#department', 'Science');
    submit();
    http
      .expectOne((r) => r.method === 'POST')
      .flush(
        { errors: { Contact: ['Keep the contact to 80 characters.'] } },
        { status: 400, statusText: 'Bad Request' },
      );
    await render();

    expect(el.querySelector('#contact-msg')?.textContent).toContain('80 characters');
    expect(el.querySelector('#contact')?.getAttribute('aria-invalid')).toBe('true');
  });

  it('ignores a slow answer to an older search', async () => {
    http.expectOne('/api/borrowers').flush([]);
    await render();

    type('input[type=search]', 'ma');
    const older = http.expectOne('/api/borrowers?search=ma');
    type('input[type=search]', 'maria');
    http.expectOne('/api/borrowers?search=maria').flush([maria]);
    await render();

    expect(older.cancelled).toBe(true);
    expect(el.querySelectorAll('tbody tr').length).toBe(1);
  });
});
