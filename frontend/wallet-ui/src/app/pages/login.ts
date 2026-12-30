import { Component, inject } from '@angular/core';
import { ReactiveFormsModule, FormBuilder, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { AuthService } from '../services/auth';
import { errorMessage } from '../services/error-message';

@Component({
  standalone: true,
  imports: [ReactiveFormsModule],
  template: `<main class="card"><h1>Employee Digital Wallet</h1>
  <form [formGroup]="form" (ngSubmit)="submit()">
    <label>Username<input formControlName="username"></label>
    <label>Password<input type="password" formControlName="password"></label>
    <button [disabled]="form.invalid || sending">{{sending?'Signing in...':'Login'}}</button>
    <p class="error">{{error}}</p>
  </form></main>`
})
export class LoginPage {
  private fb = inject(FormBuilder);
  private auth = inject(AuthService);
  private router = inject(Router);
  form = this.fb.nonNullable.group({ username: ['', Validators.required], password: ['', Validators.required] });
  sending = false;
  error = '';
  submit() {
    if (this.form.invalid) return;
    this.sending = true;
    this.error = '';
    const v = this.form.getRawValue();
    this.auth.login(v.username, v.password).subscribe({
      next: r => this.router.navigate([r.role === 'Admin' ? '/admin' : '/wallet']),
      error: e => { this.error = errorMessage(e); this.sending = false; }
    });
  }
}
