import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ReactiveFormsModule, FormBuilder, Validators } from '@angular/forms';
import { ApiService } from '../services/api';
import { AuthService } from '../services/auth';
import { errorMessage } from '../services/error-message';

@Component({
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  template: `<nav><span>Admin</span><button (click)="auth.logout()">Logout</button></nav>
  <main class="card"><h1>Admin</h1><form [formGroup]="topup" (ngSubmit)="doTopUp()">
  <h2>Top up / Status</h2><label>User ID<input type="number" formControlName="userId"></label>
  <label>Amount<input type="number" step="0.01" formControlName="amount"></label><label>Note<input maxlength="500" formControlName="note"></label>
  <button [disabled]="topup.invalid">Top up</button></form>
  <button (click)="freeze('Frozen')">Freeze</button><button (click)="freeze('Active')">Activate</button>
  <p>{{message}}</p><h2>Create employee</h2><form [formGroup]="create" (ngSubmit)="createEmployee()">
  <label>Username<input formControlName="username"></label><label>Full name<input formControlName="fullName"></label>
  <label>Password<input type="password" formControlName="password"></label><label>Initial balance<input type="number" formControlName="initialBalance"></label>
  <button>Create</button></form></main>`
})
export class AdminPage implements OnInit {
  api = inject(ApiService);
  auth = inject(AuthService);
  private fb = inject(FormBuilder);
  topup = this.fb.nonNullable.group({ userId: [null as number|null, Validators.required], amount: [0 as number|null, Validators.min(0.01)], note: ['', Validators.maxLength(500)] });
  create = this.fb.nonNullable.group({ username: ['', Validators.required], fullName: ['', Validators.required], password: ['Emp@123', Validators.required], initialBalance: [0, Validators.min(0)] });
  message = '';
  ngOnInit() {}
  doTopUp() {
    const v = this.topup.getRawValue();
    this.api.topUp(v.userId!, { requestId: crypto.randomUUID(), amount: v.amount, note: v.note })
      .subscribe({ next: r => this.message = `Top-up complete. Balance ₹${r.balance}`, error: e => this.message = errorMessage(e) });
  }
  freeze(status: string) {
    const v = this.topup.getRawValue();
    this.api.setStatus(v.userId!, status).subscribe({ next: () => this.message = `Status: ${status}`, error: e => this.message = errorMessage(e) });
  }
  createEmployee() {
    if (this.create.invalid) return;
    this.api.createEmployee(this.create.getRawValue()).subscribe({ next: r => this.message = `Employee created. User ID ${r.userId}`, error: e => this.message = errorMessage(e) });
  }
}
