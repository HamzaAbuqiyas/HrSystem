import { Component, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ApiService } from '../../../core/api.service';
import { OrgChartNode } from '../../../core/models';

// One box. Its reports are loaded only when you OPEN it (lazy): a 5,000-person company is never sent at once.
// It uses ITSELF for the reports: a recursive component (any depth).
@Component({
  selector: 'app-org-node',
  imports: [RouterLink],
  templateUrl: './org-node.html',
})
export class OrgNodeComponent {
  private readonly api = inject(ApiService);
  readonly node = input.required<OrgChartNode>();
  readonly open = signal(false);
  readonly loading = signal(false);
  readonly reports = signal<OrgChartNode[] | null>(null); // null = not loaded yet

  async toggle() {
    this.open.update(o => !o);
    if (this.open() && this.reports() === null) {
      this.loading.set(true);
      try { this.reports.set(await this.api.orgChart(this.node().id)); } finally { this.loading.set(false); }
    }
  }
}
