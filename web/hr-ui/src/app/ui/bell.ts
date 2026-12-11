import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { ApiService } from '../core/api.service';
import { IconComponent } from './icon';

const SEEN_KEY = 'hr.notifications.seen';

// The bell in the top bar. Reads MY events from the Audit service every minute.
// "Unread" = newer than the last time I opened the bell (kept in localStorage: simple, per browser).
@Component({
  selector: 'app-bell',
  imports: [DatePipe, IconComponent],
  template: `
    <div class="bell">
      <button class="ghost icon-btn" (click)="toggle()" aria-label="Notifications" [attr.aria-expanded]="open()">
        <app-icon name="bell" />
        @if (unread() > 0) { <span class="bell-count">{{ unread() > 9 ? '9+' : unread() }}</span> }
      </button>
      @if (open()) {
        <div class="bell-panel" role="dialog" aria-label="Notifications">
          <header><b>Notifications</b></header>
          @for (n of items(); track n.id) {
            <div class="bell-item" [class.new]="n.occurredOnUtc > seenAt()">
              <p>{{ n.message }}</p>
              <small class="muted">{{ n.occurredOnUtc | date: 'MMM d, HH:mm' }} · {{ n.source }}</small>
            </div>
          } @empty { <p class="empty">You're all caught up.</p> }
        </div>
      }
    </div>
  `,
})
export class BellComponent {
  private readonly api = inject(ApiService);
  readonly items = signal<{ id: string; source: string; occurredOnUtc: string; message: string }[]>([]);
  readonly open = signal(false);
  readonly seenAt = signal(localStorage.getItem(SEEN_KEY) ?? '');
  readonly unread = computed(() => this.items().filter(n => n.occurredOnUtc > this.seenAt()).length);

  constructor() {
    this.refresh();
    const timer = setInterval(() => this.refresh(), 60_000);
    inject(DestroyRef).onDestroy(() => clearInterval(timer));
  }

  toggle() {
    const opening = !this.open();
    this.open.set(opening);
    if (!opening) this.markSeen(); // closing = I've seen them (keeps the "new" highlight while the panel is open)
  }

  private markSeen() {
    const newest = this.items()[0]?.occurredOnUtc;
    if (newest) { localStorage.setItem(SEEN_KEY, newest); this.seenAt.set(newest); }
  }

  private async refresh() {
    try { this.items.set(await this.api.notifications()); } catch { /* the bell must never break the page */ }
  }
}
