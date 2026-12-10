import { Component, OnInit, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ApiService, errorMessage } from '../core/api.service';
import { OrgChartNode } from '../core/models';

// One box + its reports. It uses ITSELF for the reports: a recursive component (any depth).
@Component({
  selector: 'app-org-node',
  imports: [RouterLink],
  template: `
    <div class="org-node">
      <a class="org-box" [routerLink]="['/employees', node().id]">
        <b>{{ node().name }}</b>
        <span>{{ node().jobTitle }}</span>
        <small>{{ node().departmentName }}</small>
      </a>
      @if (node().reports.length) {
        <div class="org-children">
          @for (child of node().reports; track child.id) { <app-org-node [node]="child" /> }
        </div>
      }
    </div>
  `,
})
export class OrgNodeComponent {
  readonly node = input.required<OrgChartNode>();
}

@Component({
  selector: 'app-org-chart',
  imports: [OrgNodeComponent],
  template: `
    <h2>Org chart</h2>
    <p class="muted">Who reports to whom. Click a person to open their profile.</p>
    @if (error()) { <p class="error">{{ error() }}</p> }
    <div class="org-chart">
      @for (root of roots(); track root.id) { <app-org-node [node]="root" /> }
    </div>
  `,
})
export class OrgChartPage implements OnInit {
  private readonly api = inject(ApiService);
  readonly roots = signal<OrgChartNode[]>([]);
  readonly error = signal('');

  async ngOnInit() {
    try { this.roots.set(await this.api.orgChart()); } catch (e) { this.error.set(errorMessage(e)); }
  }
}
