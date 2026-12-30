import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { ApiService } from '../services/api';
import { AuthService } from '../services/auth';

@Component({
  standalone: true,
  imports: [CommonModule, RouterLink],
  template: `<nav><span>{{auth.role()}}</span><button (click)="auth.logout()">Logout</button></nav>
  <main class="card"><h1>Wallet</h1><p *ngIf="wallet">Balance: ₹{{wallet.balance | number:'1.2-2'}}</p>
  <p *ngIf="wallet">Status: {{wallet.status}}</p><p *ngIf="wallet">Used today: ₹{{wallet.usedToday}}</p>
  <p *ngIf="wallet">Remaining today: ₹{{wallet.remainingToday}}</p>
  <a routerLink="/transfer">Transfer</a> <a routerLink="/history">History</a></main>`
})
export class WalletPage implements OnInit {
  api = inject(ApiService);
  auth = inject(AuthService);
  wallet: any;
  ngOnInit() { this.api.wallet().subscribe(v => this.wallet = v); }
}
