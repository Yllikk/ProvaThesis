import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, catchError, map, throwError, timeout } from 'rxjs';
import { environment } from '../../environments/environment';
import { AuthResponse, User } from '../models/user.model';
import { apiErrorMessage } from './api-error';

interface StoredSession {
  accessToken: string;
  expiresAt: string;
  user: User;
}

@Injectable({
  providedIn: 'root',
})
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly storageKey = 'thesis_auth_v1';
  private readonly apiUrl = `${environment.apiBaseUrl}/auth`;
  private readonly requestTimeoutMs = 20_000;

  login(email: string, password: string): Observable<User> {
    return this.http
      .post<AuthResponse>(`${this.apiUrl}/login`, { email, password })
      .pipe(
        timeout(this.requestTimeoutMs),
        map((response) => this.persistSession(response)),
        catchError((error) => throwError(() => apiErrorMessage(error, 'Unable to sign in.'))),
      );
  }

  register(fullName: string, email: string, password: string): Observable<User> {
    return this.http
      .post<AuthResponse>(`${this.apiUrl}/register`, { fullName, email, password })
      .pipe(
        timeout(this.requestTimeoutMs),
        map((response) => this.persistSession(response)),
        catchError((error) => throwError(() => apiErrorMessage(error, 'Unable to create account.'))),
      );
  }

  logout(): void {
    localStorage.removeItem(this.storageKey);
  }

  isLoggedIn(): boolean {
    const session = this.readSession();
    if (!session?.accessToken) {
      return false;
    }

    if (session.expiresAt && new Date(session.expiresAt).getTime() <= Date.now()) {
      this.logout();
      return false;
    }

    return true;
  }

  getCurrentUser(): User | null {
    return this.isLoggedIn() ? (this.readSession()?.user ?? null) : null;
  }

  getAccessToken(): string | null {
    if (!this.isLoggedIn()) {
      return null;
    }
    return this.readSession()?.accessToken ?? null;
  }

  private persistSession(response: AuthResponse): User {
    const user: User = {
      id: String(response.user.id),
      fullName: response.user.fullName,
      email: response.user.email,
      role: response.user.role,
      createdAt: response.user.createdAt,
      lastLoginAt: response.user.lastLoginAt,
    };

    const session: StoredSession = {
      accessToken: response.accessToken,
      expiresAt: response.expiresAt,
      user,
    };
    localStorage.setItem(this.storageKey, JSON.stringify(session));
    return user;
  }

  private readSession(): StoredSession | null {
    const raw = localStorage.getItem(this.storageKey);
    if (!raw) {
      return null;
    }

    try {
      return JSON.parse(raw) as StoredSession;
    } catch {
      localStorage.removeItem(this.storageKey);
      return null;
    }
  }
}
