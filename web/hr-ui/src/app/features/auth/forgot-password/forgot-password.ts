import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../../core/auth.service';

// Step 1 of a password reset: ask for the email. The answer is ALWAYS the same (the API never says if the email exists).
@Component({
  selector: 'app-forgot-password',
  imports: [FormsModule, RouterLink],
  templateUrl: './forgot-password.html',
})
export class ForgotPasswordPage {
  private readonly auth = inject(AuthService);

  email = '';
  readonly sent = signal(false);
  readonly busy = signal(false);

  async submit() {
    this.busy.set(true);
    try {
      await this.auth.forgotPassword(this.email);
    } catch {
      // Same screen even on an error: nothing to learn from it, and the user can try again later.
    } finally {
      this.sent.set(true);
      this.busy.set(false);
    }
  }
}
