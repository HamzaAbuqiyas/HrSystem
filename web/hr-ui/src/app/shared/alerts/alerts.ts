import { Component, input } from '@angular/core';

// The red error and green success messages every page shows after an action.
//   <app-alerts [error]="error()" [success]="message()" />
@Component({
  selector: 'app-alerts',
  templateUrl: './alerts.html',
})
export class AlertsComponent {
  readonly error = input<string | null>();
  readonly success = input<string | null>();
}
