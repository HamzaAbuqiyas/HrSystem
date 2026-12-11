import { Component, OnInit, inject, signal } from '@angular/core';
import { ApiService, errorMessage } from '../../../core/api.service';
import { OrgChartNode } from '../../../core/models';
import { OrgNodeComponent } from '../org-node/org-node';
import { AlertsComponent } from '../../../shared/alerts/alerts';
import { PageHeaderComponent } from '../../../shared/page-header/page-header';

@Component({
  selector: 'app-org-chart',
  imports: [PageHeaderComponent, AlertsComponent, OrgNodeComponent],
  templateUrl: './org-chart.html',
})
export class OrgChartPage implements OnInit {
  private readonly api = inject(ApiService);
  readonly roots = signal<OrgChartNode[]>([]);
  readonly error = signal('');

  async ngOnInit() {
    try { this.roots.set(await this.api.orgChart()); } catch (e) { this.error.set(errorMessage(e)); }
  }
}
