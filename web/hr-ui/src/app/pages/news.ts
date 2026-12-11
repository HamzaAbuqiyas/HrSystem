import { Component, OnInit, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ApiService, errorMessage } from '../core/api.service';
import { AuthService } from '../core/auth.service';
import { Announcement, AnnouncementCategory, LookupItem } from '../core/models';
import { IconComponent } from '../ui/icon';

@Component({
  selector: 'app-news',
  imports: [FormsModule, DatePipe, IconComponent],
  template: `
    <div class="page-head"><div><h2>Announcements</h2><p>Company news, policies and events.</p></div></div>
    @if (error()) { <p class="error">{{ error() }}</p> }

    @if (auth.isAdmin()) {
      <form class="card" (ngSubmit)="post()">
        <h3>New announcement</h3>
        <div class="row">
          <label>Title <input name="t" [(ngModel)]="form.title" required maxlength="200" /></label>
          <label>Category <select name="c" [(ngModel)]="form.category">@for (c of categories(); track c.id) { <option>{{ c.name }}</option> }</select></label>
        </div>
        <label>Text <textarea name="b" rows="3" [(ngModel)]="form.body" required maxlength="4000"></textarea></label>
        <div class="row-end"><label class="check-label"><input name="p" type="checkbox" [(ngModel)]="form.pinned" /> Pin to the top</label><span class="topbar-spacer"></span><button type="submit">Publish</button></div>
      </form>
    }

    @for (a of items(); track a.id) {
      <article class="card news" [class.pinned]="a.pinned">
        <div class="news-top">
          <span class="cat" [attr.data-cat]="a.category">{{ a.category }}</span>
          @if (a.pinned) { <span class="badge info">Pinned</span> }
          <small class="muted">{{ a.publishedAtUtc | date: 'MMM d, y' }} · {{ a.author }}</small>
          <span class="topbar-spacer"></span>
          @if (auth.isAdmin()) { <button class="ghost small" (click)="remove(a)">Delete</button> }
        </div>
        <h3>{{ a.title }}</h3>
        <p class="news-body">{{ a.body }}</p>
      </article>
    } @empty { <div class="card empty"><app-icon name="megaphone" [size]="36" /><p>No announcements yet.</p></div> }
  `,
})
export class NewsPage implements OnInit {
  protected readonly auth = inject(AuthService);
  private readonly api = inject(ApiService);
  readonly categories = signal<LookupItem[]>([]); // admin-managed list (Settings)
  readonly items = signal<Announcement[]>([]);
  readonly error = signal('');
  form = { title: '', body: '', category: '' as AnnouncementCategory, pinned: false };

  async ngOnInit() {
    if (this.auth.isAdmin()) {
      this.categories.set(await this.api.lookups('engagement', 'AnnouncementCategory'));
      this.form.category = this.categories()[0]?.name ?? '';
    }
    await this.load();
  }
  async post() {
    try { await this.api.postAnnouncement(this.form); this.form = { title: '', body: '', category: this.categories()[0]?.name ?? '', pinned: false }; await this.load(); }
    catch (e) { this.error.set(errorMessage(e)); }
  }
  async remove(a: Announcement) {
    if (!confirm(`Delete "${a.title}"?`)) return;
    try { await this.api.deleteAnnouncement(a.id); await this.load(); } catch (e) { this.error.set(errorMessage(e)); }
  }
  private async load() { try { this.items.set(await this.api.announcements(50)); } catch (e) { this.error.set(errorMessage(e)); } }
}
