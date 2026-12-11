import { Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { filter, map } from 'rxjs';
import { AuthService } from './core/auth.service';
import { BellComponent } from './ui/bell';
import { IconComponent } from './ui/icon';

interface NavItem { label: string; route: string; icon: string; show?: 'manager' | 'admin' | 'employee'; }
interface NavGroup { title: string; items: NavItem[]; }

// The whole menu in ONE place. "show" hides an item from people who can't use it (the API still checks!).
const NAV: NavGroup[] = [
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
  ] },
];

@Component({
  imports: [RouterOutlet, RouterLink, RouterLinkActive, IconComponent, BellComponent],
  selector: 'app-root',
  styleUrl: './app.css',
  templateUrl: './app.html',
})
export class App {
  protected readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  protected readonly menuOpen = signal(false);
  private readonly url = toSignal(this.router.events.pipe(
    filter(e => e instanceof NavigationEnd), map(e => (e as NavigationEnd).urlAfterRedirects)), { initialValue: this.router.url });

  protected readonly groups = computed(() => NAV
    .map(g => ({ ...g, items: g.items.filter(i => this.visible(i)) }))
    .filter(g => g.items.length > 0));

  // The top bar title = the menu item that matches the current URL (longest match wins).
  protected readonly crumb = computed(() => {
    const path = this.url().split("?")[0];
    if (path.startsWith("/employees/")) return { group: "People", label: "Employee profile" };
    const matches = NAV.flatMap(g => g.items.map(i => ({ group: g.title, ...i })))
      .filter(i => (i.route === "/" ? path === "/" : path.startsWith(i.route)))
      .sort((a, b) => b.route.length - a.route.length);
    return matches[0] ?? { group: "", label: "" };
  });

  // Public pages (careers) never get the app shell, even when someone is logged in.
  protected readonly isPublic = computed(() => this.url().startsWith('/careers'));

  protected readonly initials = computed(() => (this.auth.user()?.email ?? '?').slice(0, 2).toUpperCase());
  protected readonly roleLabel = computed(() => this.auth.user()?.roles.join(' · ') ?? '');

  private visible(item: NavItem) {
    switch (item.show) {
      case 'admin': return this.auth.isAdmin();
      case 'manager': return this.auth.isManagerOrAdmin();
      case 'employee': return !!this.auth.user()?.employeeId;
      default: return true;
    }
  }
}
