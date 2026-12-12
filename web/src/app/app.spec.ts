import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';

import { App } from './app';
import { routes } from './app.routes';

describe('App', () => {
  it('shows the Hiram header', async () => {
    await TestBed.configureTestingModule({
      imports: [App],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();

    const fixture = TestBed.createComponent(App);
    await fixture.whenStable();
    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelector('.brand')?.textContent).toContain('Hiram');
  });

  it('opens Borrowers from the navigation and marks it as the current page', async () => {
    await TestBed.configureTestingModule({
      imports: [App],
      providers: [provideRouter(routes), provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();

    const fixture = TestBed.createComponent(App);
    await TestBed.inject(Router).navigateByUrl('/');
    const el = fixture.nativeElement as HTMLElement;
    const link = () =>
      [...el.querySelectorAll('nav a')].find((a) => a.textContent === 'Borrowers') as HTMLElement;
    link().click();
    await fixture.whenStable();

    expect(TestBed.inject(Router).url).toBe('/borrowers');
    expect(link().getAttribute('aria-current')).toBe('page');
  });
});
