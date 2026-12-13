import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { Item } from './item';
import { ItemsPage } from './items-page';

const projector: Item = {
  id: 1,
  assetTag: 'PROJ-001',
  name: 'Epson projector',
  category: 'Projectors',
  condition: 'NeedsRepair',
  notes: 'Faculty room',
  archived: false,
  createdAt: '2026-12-01T00:00:00Z',
};

describe('ItemsPage', () => {
  let fixture: ComponentFixture<ItemsPage>;
  let http: HttpTestingController;
  let el: HTMLElement;

  async function render(): Promise<void> {
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();
  }

  function fill(id: string, value: string): void {
    const input = el.querySelector<HTMLInputElement>(`#${id}`)!;
    input.value = value;
    input.dispatchEvent(new Event('input'));
  }

  function submit(): void {
    el.querySelector<HTMLFormElement>('form')!.dispatchEvent(new Event('submit'));
  }

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ItemsPage],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(ItemsPage);
    el = fixture.nativeElement;
  });

  afterEach(() => http.verify());

  it('lists items with a readable condition', async () => {
    http.expectOne('/api/items').flush([projector]);
    await render();

    const row = el.querySelector('tbody tr')!;
    expect(row.textContent).toContain('PROJ-001');
    expect(row.textContent).toContain('Epson projector');
    expect(row.querySelector('.chip')?.textContent?.trim()).toBe('Needs repair');
    expect(row.querySelector('a')?.getAttribute('href')).toBe('/items/1');
  });

  it('shows an empty state when there are no items', async () => {
    http.expectOne('/api/items').flush([]);
    await render();

    expect(el.textContent).toContain('No items yet.');
  });

  it('shows field messages without calling the API when the form is empty', async () => {
    http.expectOne('/api/items').flush([]);
    await render();

    submit();
    await render();

    expect(el.querySelector('#assetTag-msg')?.textContent).toContain('Enter an asset tag');
    expect(el.textContent).toContain("Enter the item's name.");
    http.expectNone('/api/items', 'POST');
  });

  it('shows the API message under the tag when the tag is already used', async () => {
    http.expectOne('/api/items').flush([]);
    await render();

    fill('assetTag', 'proj-001');
    fill('name', 'Projector');
    fill('category', 'Projectors');
    submit();

    const post = http.expectOne((r) => r.method === 'POST' && r.url === '/api/items');
    expect(post.request.body).toMatchObject({ assetTag: 'proj-001', notes: null });
    post.flush(
      { title: 'Asset tag already used', detail: 'Another item already has the tag PROJ-001.' },
      { status: 409, statusText: 'Conflict' },
    );
    await render();

    const tagInput = el.querySelector('#assetTag')!;
    expect(tagInput.getAttribute('aria-invalid')).toBe('true');
    expect(el.querySelector('#assetTag-msg')?.textContent).toContain(
      'already has the tag PROJ-001',
    );
  });

  it('adds an item, confirms it and reloads the list', async () => {
    http.expectOne('/api/items').flush([]);
    await render();

    fill('assetTag', 'PROJ-001');
    fill('name', 'Epson projector');
    fill('category', 'Projectors');
    submit();

    http.expectOne((r) => r.method === 'POST').flush(projector);
    http.expectOne('/api/items').flush([projector]);
    await render();

    expect(el.textContent).toContain('Added Epson projector (PROJ-001).');
    expect(el.querySelectorAll('tbody tr').length).toBe(1);
    expect(el.querySelector<HTMLInputElement>('#assetTag')!.value).toBe('');
  });
});
