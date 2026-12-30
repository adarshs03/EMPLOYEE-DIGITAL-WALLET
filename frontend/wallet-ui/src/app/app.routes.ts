import { Routes } from '@angular/router';
import { LoginPage } from './pages/login';
import { WalletPage } from './pages/wallet';
import { TransferPage } from './pages/transfer';
import { HistoryPage } from './pages/history';
import { AdminPage } from './pages/admin';
import { roleGuard } from './role.guard';

export const routes: Routes = [
  { path: '', redirectTo: 'login', pathMatch: 'full' },
  { path: 'login', component: LoginPage },
  { path: 'wallet', component: WalletPage, canActivate: [roleGuard(['Employee'])] },
  { path: 'transfer', component: TransferPage, canActivate: [roleGuard(['Employee'])] },
  { path: 'history', component: HistoryPage, canActivate: [roleGuard(['Employee', 'Admin'])] },
  { path: 'admin', component: AdminPage, canActivate: [roleGuard(['Admin'])] },
  { path: '**', redirectTo: 'login' }
];
