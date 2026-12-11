import { DatePipe } from '@angular/common';
import { Component, effect, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiService, errorMessage } from '../../../core/api.service';
import { AuthService } from '../../../core/auth.service';
import { DocumentCategory, EmployeeDocument, LookupItem } from '../../../core/models';
import { humanize } from '../../../core/lookups';
import { AlertsComponent } from '../../../shared/alerts/alerts';


// Shown on a profile page: the employee's files (contract, ID, certificates...).
@Component({
  selector: 'app-documents',
  imports: [AlertsComponent, FormsModule, DatePipe],
  templateUrl: './documents.html',
})
export class DocumentsComponent {
  protected readonly auth = inject(AuthService);
  private readonly api = inject(ApiService);

  readonly employeeId = input.required<string>();
  readonly documents = signal<EmployeeDocument[]>([]);
  readonly busy = signal(false);
  readonly error = signal('');
  readonly categories = signal<LookupItem[]>([]); // admin-managed list (Settings)
  readonly label = humanize;

  category: DocumentCategory = '';
  file: File | null = null;

  constructor() {
    this.api.lookups('employees', 'DocumentCategory').then(list => { this.categories.set(list); this.category ||= list[0]?.name ?? ''; });
    effect(() => { this.load(this.employeeId()); });
  }

  pick(files: FileList | null) {
    this.file = files?.[0] ?? null;
    this.error.set(this.file && this.file.size > 5 * 1024 * 1024 ? 'This file is bigger than 5 MB.' : '');
  }

  size(bytes: number) { return bytes < 1024 * 1024 ? `${Math.max(1, Math.round(bytes / 1024))} KB` : `${(bytes / 1024 / 1024).toFixed(1)} MB`; }

  async upload() {
    if (!this.file) return;
    this.busy.set(true); this.error.set('');
    try {
      await this.api.uploadDocument(this.employeeId(), this.file, this.category);
      this.file = null;
      await this.load(this.employeeId());
    } catch (e) { this.error.set(errorMessage(e)); } finally { this.busy.set(false); }
  }

  async download(d: EmployeeDocument) {
    try { await this.api.downloadDocument(d); } catch (e) { this.error.set(errorMessage(e)); }
  }

  async remove(d: EmployeeDocument) {
    if (!confirm(`Delete ${d.fileName}?`)) return;
    try { await this.api.deleteDocument(d); await this.load(this.employeeId()); } catch (e) { this.error.set(errorMessage(e)); }
  }

  private async load(id: string) {
    try { this.documents.set(await this.api.documents(id)); } catch (e) { this.error.set(errorMessage(e)); }
  }
}
