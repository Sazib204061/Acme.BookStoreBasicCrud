import { authGuard, permissionGuard } from '@abp/ng.core';
import { Routes } from '@angular/router';

export const APP_ROUTES: Routes = [
  {
    path: '',
    pathMatch: 'full',
    loadComponent: () => import('./home/home.component').then(c => c.HomeComponent),
  },
  {
    path: 'books',
    loadComponent: () => import('./books/book-list/book-list.component').then(c => c.BookListComponent),
  },
  {
    path: 'books/create',
    loadComponent: () => import('./books/book-create/book-create.component').then(c => c.BookCreateComponent),
  },
  {
    path: 'books/edit/:id',
    loadComponent: () => import('./books/book-edit/book-edit.component').then(c => c.BookEditComponent),
  },
  {
    path: 'account',
    loadChildren: () => import('@abp/ng.account').then(c => c.createRoutes()),
  },
  {
    path: 'identity',
    loadChildren: () => import('@abp/ng.identity').then(c => c.createRoutes()),
  },
  {
    path: 'tenant-management',
    loadChildren: () => import('@abp/ng.tenant-management').then(c => c.createRoutes()),
  },
  {
    path: 'setting-management',
    loadChildren: () => import('@abp/ng.setting-management').then(c => c.createRoutes()),
  },
];
