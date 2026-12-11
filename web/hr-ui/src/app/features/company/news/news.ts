import { Component, OnInit, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ApiService, errorMessage } from '../../../core/api.service';
import { AuthService } from '../../../core/auth.service';
import { Announcement, AnnouncementCategory, LookupItem } from '../../../core/models';
import { IconComponent } from '../../../shared/icon/icon';
import { AlertsComponent } from '../../../shared/alerts/alerts';
import { PageHeaderComponent } from '../../../shared/page-header/page-header';

@Component({
  selector: 'app-news',
  imports: [PageHeaderComponent, AlertsComponent, FormsModule, DatePipe, IconComponent],
  templateUrl: './news.html',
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
