import { Routes } from '@angular/router';
import { authGuard } from './core/auth/auth.guard';

export const routes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    loadComponent: () => import('./overview/overview').then((module) => module.OverviewPage),
  },
  {
    path: 'login',
    loadComponent: () => import('./auth/auth-page').then((module) => module.AuthPage),
  },
  {
    path: 'register',
    loadComponent: () => import('./auth/auth-page').then((module) => module.AuthPage),
  },
  {
    path: 'organization',
    canActivate: [authGuard],
    loadComponent: () => import('./organization/organization-page').then((module) => module.OrganizationPage),
  },
  {
    path: 'attendance',
    canActivate: [authGuard],
    loadComponent: () => import('./attendance/attendance-page').then((module) => module.AttendancePage),
  },
  {
    path: 'employees/new',
    canActivate: [authGuard],
    loadComponent: () => import('./employees/employee-form').then((module) => module.EmployeeFormPage),
  },
  {
    path: 'employees/:id/edit',
    canActivate: [authGuard],
    loadComponent: () => import('./employees/employee-form').then((module) => module.EmployeeFormPage),
  },
  {
    path: 'employees/:id',
    canActivate: [authGuard],
    loadComponent: () => import('./employees/employee-details').then((module) => module.EmployeeDetailsPage),
  },
  {
    path: 'employees',
    canActivate: [authGuard],
    loadComponent: () => import('./employees/employee-list').then((module) => module.EmployeeListPage),
  },
  { path: '**', redirectTo: '' },
];
