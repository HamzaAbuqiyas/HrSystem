import { Component } from '@angular/core';
import { ShellComponent } from './layout/shell/shell';

// The root component: only the app frame. Pages are shown inside it by the router.
@Component({
  selector: 'app-root',
  imports: [ShellComponent],
  template: '<app-shell />',
})
export class App {}
