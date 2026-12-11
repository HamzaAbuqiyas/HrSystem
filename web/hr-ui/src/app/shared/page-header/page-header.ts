import { Component, input } from '@angular/core';

// The top of a page: a title, an optional subtitle, and (projected) actions on the right.
//   <app-page-header title="Expenses" subtitle="Claim your money back."> <button>New</button> </app-page-header>
// A subtitle with links/HTML can be projected instead: <p subtitle>... <a>...</a></p>
@Component({
  selector: 'app-page-header',
  host: { class: 'page-head' },   // the host element IS the header (no extra wrapper div)
  templateUrl: './page-header.html',
})
export class PageHeaderComponent {
  readonly title = input.required<string>();
  readonly subtitle = input<string>();
}
