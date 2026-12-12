import { Routes } from '@angular/router';

import { BorrowersPage } from './borrowers/borrowers-page';
import { ItemsPage } from './items/items-page';

export const routes: Routes = [
  { path: '', component: ItemsPage, title: 'Items · Hiram' },
  { path: 'borrowers', component: BorrowersPage, title: 'Borrowers · Hiram' },
  { path: '**', redirectTo: '' },
];
