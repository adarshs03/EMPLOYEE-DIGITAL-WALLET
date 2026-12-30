import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Router } from '@angular/router';
import { tap } from 'rxjs';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private http = inject(HttpClient);
  private router = inject(Router);
  baseUrl = 'http://localhost:5001';

  login(username: string, password: string) {
    return this.http.post<any>(`${this.baseUrl}/api/auth/login`, { username, password }).pipe(
      tap(result => {
        sessionStorage.setItem('token', result.token);
        sessionStorage.setItem('role', result.role);
        sessionStorage.setItem('name', result.name);
        sessionStorage.setItem('userId', String(result.userId));
      })
    );
  }

  logout() {
    sessionStorage.clear();
    this.router.navigate(['/login']);
  }

  token() { return sessionStorage.getItem('token'); }
  role() { return sessionStorage.getItem('role'); }
  isLoggedIn() { return !!this.token(); }
}
