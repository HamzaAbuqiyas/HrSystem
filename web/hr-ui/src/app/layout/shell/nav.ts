// The whole menu in ONE place. "show" hides an item from people who can't use it (the API still checks!).
export interface NavItem { label: string; route: string; icon: string; show?: 'manager' | 'admin' | 'employee'; }
export interface NavGroup { title: string; items: NavItem[]; }

export const NAV: NavGroup[] = [
  { title: 'Overview', items: [
    { label: 'Dashboard', route: '/', icon: 'home' },
    { label: 'Reports', route: '/reports', icon: 'chart', show: 'admin' },
  ] },
  { title: 'People', items: [
    { label: 'Employees', route: '/employees', icon: 'users' },
    { label: 'Org chart', route: '/org-chart', icon: 'org' },
    { label: 'Onboarding', route: '/onboarding', icon: 'clipboard' },
    { label: 'Recruitment', route: '/recruitment', icon: 'briefcase', show: 'manager' },
  ] },
  { title: 'Growth', items: [
    { label: 'Goals', route: '/goals', icon: 'target' },
    { label: 'Performance', route: '/reviews', icon: 'star' },
    { label: 'Training', route: '/training', icon: 'book' },
  ] },
  { title: 'Time off', items: [
    { label: 'My leave', route: '/leaves', icon: 'leave' },
    { label: 'Team calendar', route: '/calendar', icon: 'calendar' },
    { label: 'Approvals', route: '/approvals', icon: 'check', show: 'manager' },
  ] },
  { title: 'Pay', items: [
    { label: 'My payslips', route: '/payslips', icon: 'wallet' },
    { label: 'Expenses', route: '/expenses', icon: 'receipt' },
    { label: 'Payroll', route: '/payroll', icon: 'payroll', show: 'admin' },
  ] },
  { title: 'Company', items: [
    { label: 'Announcements', route: '/news', icon: 'megaphone' },
    { label: 'Surveys', route: '/surveys', icon: 'poll' },
    { label: 'Equipment', route: '/assets', icon: 'laptop' },
    { label: 'Audit log', route: '/audit', icon: 'shield', show: 'admin' },
    { label: 'Settings', route: '/settings', icon: 'sliders', show: 'admin' },
  ] },
];
