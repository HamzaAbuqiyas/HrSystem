import { Routes } from '@angular/router';
import { adminGuard, authGuard, managerGuard } from './core/auth.guard';

// Each page is loaded only when it is opened (lazy loading).
export const routes: Routes = [
  { path: 'login', loadComponent: () => import('./pages/login').then(m => m.LoginPage) },
  { path: 'careers', loadComponent: () => import('./pages/careers').then(m => m.CareersPage) },   // public: no guard
  { path: '', canActivate: [authGuard], loadComponent: () => import('./pages/dashboard').then(m => m.DashboardPage) },
  { path: 'employees', canActivate: [authGuard], loadComponent: () => import('./pages/employees').then(m => m.EmployeesPage) },
  { path: 'employees/:id', canActivate: [authGuard], loadComponent: () => import('./pages/profile').then(m => m.ProfilePage) },
  { path: 'org-chart', canActivate: [authGuard], loadComponent: () => import('./pages/org-chart').then(m => m.OrgChartPage) },
  { path: 'calendar', canActivate: [authGuard], loadComponent: () => import('./pages/calendar').then(m => m.CalendarPage) },
  { path: 'leaves', canActivate: [authGuard], loadComponent: () => import('./pages/leaves').then(m => m.LeavesPage) },
  { path: 'reviews', canActivate: [authGuard], loadComponent: () => import('./pages/reviews').then(m => m.ReviewsPage) },
  { path: 'payslips', canActivate: [authGuard], loadComponent: () => import('./pages/payslips').then(m => m.PayslipsPage) },
  { path: 'payroll', canActivate: [authGuard, adminGuard], loadComponent: () => import('./pages/payroll').then(m => m.PayrollPage) },
  { path: 'reports', canActivate: [authGuard, adminGuard], loadComponent: () => import('./pages/reports/reports').then(m => m.ReportsPage) },
  { path: 'approvals', canActivate: [authGuard, managerGuard], loadComponent: () => import('./pages/approvals').then(m => m.ApprovalsPage) },
  { path: 'recruitment', canActivate: [authGuard, managerGuard], loadComponent: () => import('./pages/recruitment').then(m => m.RecruitmentPage) },
  { path: 'expenses', canActivate: [authGuard], loadComponent: () => import('./pages/expenses').then(m => m.ExpensesPage) },
  { path: 'assets', canActivate: [authGuard], loadComponent: () => import('./pages/assets').then(m => m.AssetsPage) },
  { path: 'audit', canActivate: [authGuard, adminGuard], loadComponent: () => import('./pages/audit').then(m => m.AuditPage) },
  { path: 'onboarding', canActivate: [authGuard], loadComponent: () => import('./pages/onboarding').then(m => m.OnboardingPage) },
  { path: 'goals', canActivate: [authGuard], loadComponent: () => import('./pages/goals').then(m => m.GoalsPage) },
  { path: 'training', canActivate: [authGuard], loadComponent: () => import('./pages/training').then(m => m.TrainingPage) },
  { path: 'news', canActivate: [authGuard], loadComponent: () => import('./pages/news').then(m => m.NewsPage) },
  { path: 'surveys', canActivate: [authGuard], loadComponent: () => import('./pages/surveys').then(m => m.SurveysPage) },
  { path: '**', redirectTo: '' },
];
