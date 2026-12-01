import { Routes } from '@angular/router';

import { ItemsPage } from './items/items-page';

export const routes: Routes = [
  { path: '', component: ItemsPage, title: 'Items · Hiram' },
  { path: '**', redirectTo: '' },
];
