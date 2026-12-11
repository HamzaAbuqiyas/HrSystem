import { DatePipe } from '@angular/common';
import { Component, effect, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ApiService, errorMessage } from '../core/api.service';
import { AuthService } from '../core/auth.service';
import { DocumentCategory, EmployeeDocument, LookupItem } from '../core/models';
import { humanize } from '../core/lookups';


// Shown on a profile page: the employee's files (contract, ID, certificates...).
@Component({
  selector: 'app-documents',
  imports: [FormsModule, DatePipe],
  template: `
    <section class="card">
      <h3>Documents</h3>
      <form class="toolbar" (ngSubmit)="upload()">
        <select name="cat" [(ngModel)]="category">
          @for (c of categories(); track c.id) { <option [value]="c.name">{{ label(c.name) }}</option> }
        </select>
        <input #picker type="file" name="file" accept=".pdf,.png,.jpg,.jpeg" (change)="pick(picker.files)" />
        <button type="submit" class="small" [disabled]="!file || busy()">{{ busy() ? 'Uploading…' : 'Upload' }}</button>
      </form>
      <p class="muted small-note">PDF, PNG or JPG, 5 MB max.</p>
      @if (error()) { <p class="error">{{ error() }}</p> }

      <table class="compact">
        <tbody>
          @for (d of documents(); track d.id) {
            <tr>
              <td>📄 <a href="" (click)="$event.preventDefault(); download(d)">{{ d.fileName }}</a></td>
              <td><span class="badge">{{ label(d.category) }}</span></td>
              <td class="muted">{{ size(d.sizeBytes) }}</td>
              <td class="muted">{{ d.uploadedAtUtc | date: 'mediumDate' }} · {{ d.uploadedBy }}</td>
              @if (auth.isAdmin()) { <td><button class="small danger" (click)="remove(d)">Delete</button></td> }
            </tr>
          } @empty { <tr><td class="muted">No documents yet.</td></tr> }
        </tbody>
      </table>
    </section>
  `,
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
