import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ApiService, errorMessage } from '../../../core/api.service';
import { PublicJob } from '../../../core/models';
import { IconComponent } from '../../../shared/icon/icon';
import { AlertsComponent } from '../../../shared/alerts/alerts';

// PUBLIC page (no login): candidates are not users of the system. The gateway lets only these 2 calls through anonymously.
@Component({
  selector: 'app-careers',
  imports: [AlertsComponent, FormsModule, RouterLink, IconComponent],
  templateUrl: './careers.html',
})
export class CareersPage implements OnInit {
  private readonly api = inject(ApiService);
  readonly jobs = signal<PublicJob[]>([]);
  readonly openJob = signal<string | null>(null);
  readonly applied = signal<string[]>([]);
  readonly error = signal('');
  form = { fullName: '', email: '', phone: '', coverLetter: '' };

  async ngOnInit() { this.jobs.set(await this.api.publicJobs()); }

  open(id: string) { this.openJob.set(id); this.error.set(''); }

  async submit(job: PublicJob) {
    this.error.set('');
    try {
      await this.api.apply(job.id, { ...this.form, phone: this.form.phone || null, coverLetter: this.form.coverLetter || null });
      this.applied.update(a => [...a, job.id]);
      this.openJob.set(null);
    } catch (e) { this.error.set(errorMessage(e)); }
  }

  typeLabel(t: string) { return t.replace(/([a-z])([A-Z])/g, '$1-$2'); }
  salary(j: PublicJob) {
    const f = (n: number | null) => n?.toLocaleString('en-US') ?? '';
    return j.salaryMin && j.salaryMax ? `$${f(j.salaryMin)} – $${f(j.salaryMax)} / month` : `$${f(j.salaryMin ?? j.salaryMax)} / month`;
  }
}
