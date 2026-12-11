import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from "@angular/router";
import { AuthService } from '../core/auth.service';

@Component({
  selector: 'app-login',
  imports: [FormsModule, RouterLink],
  template: `
    <div class="login">
      <section class="login-art">
        <div class="brand-row"><span class="brand-mark-lg">🏢</span> <b>HrSystem</b></div>
        <div>
          <h1>Everything about your people, in one place.</h1>
          <p>Employees, time off, attendance, payroll, performance and documents: one platform built as .NET microservices.</p>
          <ul>
            <li>✓ Leave balances counted in real working days</li>
            <li>✓ Monthly payroll with PDF payslips</li>
            <li>✓ Quarterly performance reviews</li>
            <li>✓ Secure documents, roles and audit</li>
          </ul>
        </div>
        <small>© HrSystem · portfolio project</small>
      </section>
      <div class="login-form">
        <form class="card" (ngSubmit)="submit()">
          <h2>Welcome back</h2>
          <p class="muted" style="margin-top:-.5rem">Sign in to your account</p>
          <label>Work email <input name="email" type="email" [(ngModel)]="email" required autocomplete="username" placeholder="you@company.com" /></label>
          <label>Password <input name="password" type="password" [(ngModel)]="password" required autocomplete="current-password" /></label>
          @if (error()) { <p class="error">{{ error() }}</p> }
          <button type="submit" [disabled]="busy()">{{ busy() ? 'Signing in…' : 'Sign in' }}</button>
          <p class="muted" style="text-align:center;margin:0">Looking for a job? <a routerLink="/careers">See open positions →</a></p>
        </form>
      </div>
    </div>
  `,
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
