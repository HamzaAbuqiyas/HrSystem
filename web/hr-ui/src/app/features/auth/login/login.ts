import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from "@angular/router";
import { AuthService } from '../../../core/auth.service';
import { AlertsComponent } from '../../../shared/alerts/alerts';

@Component({
  selector: 'app-login',
  imports: [AlertsComponent, FormsModule, RouterLink],
  templateUrl: './login.html',
})
export class LoginPage {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  email = '';
  password = '';
  readonly error = signal('');
  readonly busy = signal(false);

  async submit() {
    this.busy.set(true);
    this.error.set('');
    try {
      await this.auth.login(this.email, this.password);
      await this.router.navigate(['/']);
    } catch {
      this.error.set('Wrong email or password.');
    } finally {
      this.busy.set(false);
    }
  }
}
