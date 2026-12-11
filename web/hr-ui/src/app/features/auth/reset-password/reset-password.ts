import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { errorMessage } from '../../../core/api.service';
import { AuthService } from '../../../core/auth.service';
import { AlertsComponent } from '../../../shared/alerts/alerts';

// Step 2: the page the email link opens (/reset-password?email=...&token=...).
@Component({
  selector: 'app-reset-password',
  imports: [FormsModule, RouterLink, AlertsComponent],
  templateUrl: './reset-password.html',
})
export class ResetPasswordPage implements OnInit {
  private readonly auth = inject(AuthService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  email = '';
  private token = '';
  password = '';
  confirm = '';
  readonly error = signal('');
  readonly done = signal(false);
  readonly busy = signal(false);

  ngOnInit() {
    const params = this.route.snapshot.queryParamMap;
    this.email = params.get('email') ?? '';
    this.token = params.get('token') ?? '';
    // The token is a secret: take it OUT of the address bar (and so out of the browser history).
    void this.router.navigate([], { replaceUrl: true, queryParams: {} });
    if (!this.token) this.error.set('This link is incomplete. Ask for a new one.');
  }

  async submit() {
    if (this.password !== this.confirm) { this.error.set('The two passwords are different.'); return; }
    this.busy.set(true);
    this.error.set('');
    try {
      await this.auth.resetPassword(this.email, this.token, this.password);
      this.done.set(true);
    } catch (e) {
      this.error.set(errorMessage(e));
    } finally {
      this.busy.set(false);
    }
  }
}
