import { Component, OnInit, inject } from '@angular/core';
import { ReactiveFormsModule, FormBuilder, Validators } from '@angular/forms';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { ApiService } from '../services/api';
import { AuthService } from '../services/auth';
import { errorMessage } from '../services/error-message';

@Component({
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, RouterLink],
  template: `<nav><a routerLink="/wallet">Wallet</a><button (click)="auth.logout()">Logout</button></nav>
  <main class="card"><h1>Transfer</h1><form [formGroup]="form" (ngSubmit)="send()">
  <label>Recipient<select formControlName="toUserId"><option [ngValue]="null">Choose</option>
  <option *ngFor="let e of employees" [ngValue]="e.id">{{e.fullName}} (@{{e.username}})</option></select></label>
  <label>Amount<input type="number" min="0.01" step="0.01" formControlName="amount"></label>
  <label>Note<input maxlength="500" formControlName="note"></label>
  <button [disabled]="form.invalid || sending">{{sending?'Sending...':'Transfer'}}</button>
  <p>{{message}}</p></form></main>`
})
export class TransferPage implements OnInit {
  private fb = inject(FormBuilder);
  api = inject(ApiService);
  auth = inject(AuthService);
  employees: any[] = [];
  requestId = crypto.randomUUID();
  sending = false;
  message = '';
  form = this.fb.nonNullable.group({ toUserId: [null as number|null, Validators.required], amount: [null as number|null, [Validators.required, Validators.min(0.01)]], note: ['', Validators.maxLength(500)] });
  ngOnInit() {
    this.api.employees().subscribe(v => this.employees = v.filter(x => String(x.id) !== sessionStorage.getItem('userId')));
    this.form.valueChanges.subscribe(() => this.requestId = crypto.randomUUID());
  }
  send() {
    if (this.form.invalid) return;
    this.sending = true;
    const v = this.form.getRawValue();
    this.api.transfer({ requestId: this.requestId, toUserId: v.toUserId, amount: v.amount, note: v.note }).subscribe({
      next: r => { this.message = `Transfer complete. Balance: ₹${r.senderBalance}`; this.sending = false; this.requestId = crypto.randomUUID(); },
      error: e => { this.message = errorMessage(e); this.sending = false; }
    });
  }
}
