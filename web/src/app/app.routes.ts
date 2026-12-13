import { Routes } from '@angular/router';

import { BorrowersPage } from './borrowers/borrowers-page';
import { ItemHistoryPage } from './items/item-history-page';
import { ItemsPage } from './items/items-page';
import { LoansPage } from './loans/loans-page';

export const routes: Routes = [
  { path: '', component: ItemsPage, title: 'Items · Hiram' },
  { path: 'items/:id', component: ItemHistoryPage, title: 'Item history · Hiram' },
  { path: 'loans', component: LoansPage, title: 'Loans · Hiram' },
  { path: 'borrowers', component: BorrowersPage, title: 'Borrowers · Hiram' },
  { path: '**', redirectTo: '' },
];
