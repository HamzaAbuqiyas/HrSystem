import { Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { filter, map } from 'rxjs';
import { AuthService } from '../../core/auth.service';
import { BellComponent } from '../../shared/bell/bell';
import { IconComponent } from '../../shared/icon/icon';
import { NAV, NavItem } from './nav';

// The app frame: sidebar menu + top bar around the current page (hidden on login and the public careers page).
@Component({
  imports: [RouterOutlet, RouterLink, RouterLinkActive, IconComponent, BellComponent],
  selector: 'app-shell',
  styleUrl: './shell.css',
  templateUrl: './shell.html',
})
export class ShellComponent {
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

  // Public pages (careers, password reset) never get the app shell, even when someone is logged in.
  protected readonly isPublic = computed(() => ['/careers', '/forgot-password', '/reset-password'].some(p => this.url().startsWith(p)));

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
