import { Component, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { OrgChartNode } from '../../../core/models';

// One box + its reports. It uses ITSELF for the reports: a recursive component (any depth).
@Component({
  selector: 'app-org-node',
  imports: [RouterLink],
  templateUrl: './org-node.html',
})
export class OrgNodeComponent {
  readonly node = input.required<OrgChartNode>();
}
