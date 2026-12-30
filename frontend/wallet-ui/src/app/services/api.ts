import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { AuthService } from './auth';

@Injectable({ providedIn: 'root' })
export class ApiService {
  private http = inject(HttpClient);
  private auth = inject(AuthService);

  wallet() { return this.http.get<any>(`${this.auth.baseUrl}/api/wallet/me`); }
  employees() { return this.http.get<any[]>(`${this.auth.baseUrl}/api/employees`); }
  transfer(body: any) { return this.http.post<any>(`${this.auth.baseUrl}/api/transfers`, body); }
  history(from?: string, to?: string, page = 1, pageSize = 20) {
    let params = new HttpParams().set('page', page).set('pageSize', pageSize);
    if (from) params = params.set('from', from);
    if (to) params = params.set('to', to);
    return this.http.get<any>(`${this.auth.baseUrl}/api/transactions`, { params });
  }
  topUp(userId: number, body: any) {
    return this.http.post<any>(`${this.auth.baseUrl}/api/admin/wallets/${userId}/topup`, body);
  }
  setStatus(userId: number, status: string) {
    return this.http.put<any>(`${this.auth.baseUrl}/api/admin/wallets/${userId}/status`, { status });
  }
  createEmployee(body: any) {
    return this.http.post<any>(`${this.auth.baseUrl}/api/admin/employees`, body);
  }
  reverse(transactionId: number) {
    return this.http.post<any>(`${this.auth.baseUrl}/api/admin/transactions/${transactionId}/reverse`, {});
  }
}
