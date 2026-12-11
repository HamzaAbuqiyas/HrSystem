import { Routes } from '@angular/router';
import { adminGuard, authGuard, managerGuard } from './core/auth.guard';

// Each page is loaded only when it is opened (lazy loading).
export const routes: Routes = [
  { path: 'login', loadComponent: () => import('./features/auth/login/login').then(m => m.LoginPage) },
  { path: 'forgot-password', loadComponent: () => import('./features/auth/forgot-password/forgot-password').then(m => m.ForgotPasswordPage) }, // public
  { path: 'reset-password', loadComponent: () => import('./features/auth/reset-password/reset-password').then(m => m.ResetPasswordPage) },   // public (the email link)
  { path: 'careers', loadComponent: () => import('./features/recruitment/careers/careers').then(m => m.CareersPage) },   // public: no guard
  { path: '', canActivate: [authGuard], loadComponent: () => import('./features/dashboard/dashboard').then(m => m.DashboardPage) },
  { path: 'employees', canActivate: [authGuard], loadComponent: () => import('./features/people/employees-list/employees-list').then(m => m.EmployeesPage) },
  { path: 'employees/:id', canActivate: [authGuard], loadComponent: () => import('./features/people/profile/profile').then(m => m.ProfilePage) },
  { path: 'org-chart', canActivate: [authGuard], loadComponent: () => import('./features/people/org-chart/org-chart').then(m => m.OrgChartPage) },
  { path: 'calendar', canActivate: [authGuard], loadComponent: () => import('./features/leave/calendar/calendar').then(m => m.CalendarPage) },
  { path: 'leaves', canActivate: [authGuard], loadComponent: () => import('./features/leave/my-leaves/my-leaves').then(m => m.LeavesPage) },
  { path: 'reviews', canActivate: [authGuard], loadComponent: () => import('./features/growth/reviews/reviews').then(m => m.ReviewsPage) },
  { path: 'payslips', canActivate: [authGuard], loadComponent: () => import('./features/pay/payslips/payslips').then(m => m.PayslipsPage) },
  { path: 'payroll', canActivate: [authGuard, adminGuard], loadComponent: () => import('./features/pay/payroll/payroll').then(m => m.PayrollPage) },
  { path: 'reports', canActivate: [authGuard, adminGuard], loadComponent: () => import('./features/reports/reports/reports').then(m => m.ReportsPage) },
  { path: 'approvals', canActivate: [authGuard, managerGuard], loadComponent: () => import('./features/leave/approvals/approvals').then(m => m.ApprovalsPage) },
  { path: 'recruitment', canActivate: [authGuard, managerGuard], loadComponent: () => import('./features/recruitment/recruitment-board/recruitment-board').then(m => m.RecruitmentPage) },
  { path: 'expenses', canActivate: [authGuard], loadComponent: () => import('./features/pay/expenses/expenses').then(m => m.ExpensesPage) },
  { path: 'assets', canActivate: [authGuard], loadComponent: () => import('./features/company/assets/assets').then(m => m.AssetsPage) },
  { path: 'audit', canActivate: [authGuard, adminGuard], loadComponent: () => import('./features/company/audit/audit').then(m => m.AuditPage) },
  { path: 'onboarding', canActivate: [authGuard], loadComponent: () => import('./features/people/onboarding/onboarding').then(m => m.OnboardingPage) },
  { path: 'goals', canActivate: [authGuard], loadComponent: () => import('./features/growth/goals/goals').then(m => m.GoalsPage) },
  { path: 'training', canActivate: [authGuard], loadComponent: () => import('./features/growth/training/training').then(m => m.TrainingPage) },
  { path: 'news', canActivate: [authGuard], loadComponent: () => import('./features/company/news/news').then(m => m.NewsPage) },
  { path: 'surveys', canActivate: [authGuard], loadComponent: () => import('./features/company/surveys/surveys').then(m => m.SurveysPage) },
  { path: 'settings', canActivate: [authGuard, adminGuard], loadComponent: () => import('./features/admin/settings/settings').then(m => m.SettingsPage) },
  { path: '**', redirectTo: '' },
];
