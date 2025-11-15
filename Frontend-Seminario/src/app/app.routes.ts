import { Routes } from '@angular/router';
import { canActivateAuth } from './guards/auth.guard';
import { adminGuard } from './guards/admin.guard';

export const routes: Routes = [
  { path: 'login', loadComponent: () => import('./pages/login.component').then(m => m.LoginComponent) },
  { path: 'devices', canActivate: [canActivateAuth], loadComponent: () => import('./pages/devices-list.component').then(m => m.DevicesListComponent) },
  { path: 'devices/new', canActivate: [canActivateAuth], loadComponent: () => import('./pages/device-create.component').then(m => m.DeviceCreateComponent) },
  { path: 'devices/:id/edit', canActivate: [canActivateAuth], loadComponent: () => import('./pages/device-create.component').then(m => m.DeviceCreateComponent) },
  { path: 'devices/:id/configs', canActivate: [canActivateAuth], loadComponent: () => import('./pages/configs-list.component').then(m => m.ConfigsListComponent) },
  { path: 'devices/:id/compare', canActivate: [canActivateAuth], loadComponent: () => import('./pages/compare.component').then(m => m.CompareComponent) },
  { path: 'devices/:id/compare-pro', canActivate: [canActivateAuth], loadComponent: () => import('./pages/compare-pro.component').then(m => m.CompareProComponent) },
  {path: 'admin/users', loadComponent: () => import('./admin/users-admin.component').then(m => m.UsersAdminComponent), canActivate: [adminGuard]},
  { path: 'forbidden', loadComponent: () => import('./pages/forbidden.component').then(m => m.ForbiddenComponent) },
  { path: '', pathMatch: 'full', redirectTo: 'login' },
  { path: '**', redirectTo: 'login' }
];
