import { Injectable } from '@angular/core';
import { User } from '../models/user.model';

@Injectable({
  providedIn: 'root',
})
export class AuthService {
  private readonly storageKey = 'thesis_user_v2';

  login(email: string, password: string): boolean {
    if (!email || !password) {
      return false;
    }

    const existing = this.getCurrentUser();
    const now = new Date().toISOString();

    const user: User = {
      id: existing?.id ?? '1',
      fullName: existing?.fullName ?? email.split('@')[0],
      email: email,
      passwordHash: this.simpleHash(password),
      role: existing?.role ?? 'User',
      createdAt: existing?.createdAt ?? now,
      lastLoginAt: now,
    };

    localStorage.setItem(this.storageKey, JSON.stringify(user));
    return true;
  }

  register(fullName: string, email: string, password: string): boolean {
    if (!fullName || !email || !password) {
      return false;
    }

    const now = new Date().toISOString();
    const user: User = {
      id: Date.now().toString(),
      fullName: fullName,
      email: email,
      passwordHash: this.simpleHash(password),
      role: 'User',
      createdAt: now,
      lastLoginAt: now,
    };

    localStorage.setItem(this.storageKey, JSON.stringify(user));
    return true;
  }

  logout(): void {
    localStorage.removeItem(this.storageKey);
  }

  isLoggedIn(): boolean {
    return !!localStorage.getItem(this.storageKey);
  }

  getCurrentUser(): User | null {
    const data = localStorage.getItem(this.storageKey);
    if (!data) {
      return null;
    }

    const parsed = JSON.parse(data) as User & { name?: string };
    if (parsed.name && !parsed.fullName) {
      parsed.fullName = parsed.name;
    }
    return parsed as User;
  }

  private simpleHash(value: string): string {
    return 'hash_' + value.length + '_' + value.charCodeAt(0);
  }
}
