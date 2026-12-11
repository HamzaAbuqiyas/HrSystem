import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ApiService, errorMessage } from '../core/api.service';
import { PublicJob } from '../core/models';
import { IconComponent } from '../ui/icon';

// PUBLIC page (no login): candidates are not users of the system. The gateway lets only these 2 calls through anonymously.
@Component({
  selector: 'app-careers',
  imports: [FormsModule, RouterLink, IconComponent],
  template: `
    <div class="careers">
      <header class="careers-head">
        <a class="brand-row" routerLink="/careers"><span class="brand-mark-lg"><app-icon name="building" [size]="20" /></span><b>HrSystem</b></a>
        <a routerLink="/login" class="muted">Employee login →</a>
      </header>
      <section class="careers-hero">
        <h1>Join our team</h1>
        <p>We build software people love to use. Find a role that fits you.</p>
      </section>

      <div class="careers-body">
        @for (j of jobs(); track j.id) {
          <article class="card job">
            <div class="job-top">
              <div>
                <h3>{{ j.title }}</h3>
                <p class="muted">{{ j.departmentName }} · {{ j.location }} · {{ typeLabel(j.employmentType) }}</p>
              </div>
              @if (j.salaryMin || j.salaryMax) { <span class="badge info">{{ salary(j) }}</span> }
            </div>
            <p class="job-desc">{{ j.description }}</p>
            @if (applied().includes(j.id)) {
              <p class="success">✅ Application sent! Check your inbox for a confirmation email.</p>
            } @else if (openJob() === j.id) {
              <form class="apply" (ngSubmit)="submit(j)">
                <div class="row">
                  <label>Full name <input name="name" [(ngModel)]="form.fullName" required maxlength="150" /></label>
                  <label>Email <input name="email" type="email" [(ngModel)]="form.email" required maxlength="256" /></label>
                  <label>Phone <input name="phone" [(ngModel)]="form.phone" maxlength="30" /></label>
                </div>
                <label>Why you? <textarea name="cover" rows="4" [(ngModel)]="form.coverLetter" maxlength="4000"></textarea></label>
                @if (error()) { <p class="error">{{ error() }}</p> }
                <div class="row-end"><button type="button" class="ghost" (click)="openJob.set(null)">Cancel</button><button type="submit">Send application</button></div>
              </form>
            } @else {
              <button (click)="open(j.id)">Apply now</button>
            }
          </article>
        } @empty {
          <div class="card empty"><app-icon name="briefcase" [size]="36" /><p>No open positions right now. Check back soon!</p></div>
        }
      </div>
    </div>
  `,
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
