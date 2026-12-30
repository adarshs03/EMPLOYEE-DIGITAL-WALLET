import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ReactiveFormsModule, FormBuilder } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ApiService } from '../services/api';
import { AuthService } from '../services/auth';

@Component({
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, RouterLink],
  template: `<nav><a routerLink="/wallet">Wallet</a><button (click)="auth.logout()">Logout</button></nav>
  <main class="card"><h1>History</h1><form [formGroup]="form" (ngSubmit)="applyFilters()">
  <label>From<input type="date" formControlName="from"></label><label>To<input type="date" formControlName="to"></label>
  <button>Filter</button></form><table><thead><tr><th>ID</th><th>Type</th><th>Direction</th><th>Amount</th><th>Date</th><th>Note</th></tr></thead>
  <tbody><tr *ngFor="let t of result?.items"><td>{{t.id}}</td><td>{{t.type}}</td>
  <td>{{t.direction || '—'}}</td><td>₹{{t.amount}}</td><td>{{t.createdAt|date:'medium'}}</td><td>{{t.note}}</td></tr></tbody></table>
  <button [disabled]="page<=1" (click)="change(-1)">Previous</button><span>Page {{page}}</span>
  <button [disabled]="page*20>=result?.totalCount" (click)="change(1)">Next</button></main>`
})
export class HistoryPage implements OnInit {
  private fb = inject(FormBuilder);
  api = inject(ApiService);
  auth = inject(AuthService);
  form = this.fb.nonNullable.group({ from: '', to: '' });
  result: any;
  page = 1;
  ngOnInit() { this.load(); }
  load() { const v = this.form.getRawValue(); this.api.history(v.from || undefined, v.to || undefined, this.page).subscribe(r => this.result = r); }
  applyFilters() { this.page = 1; this.load(); }
  change(delta: number) { this.page += delta; this.load(); }
}
