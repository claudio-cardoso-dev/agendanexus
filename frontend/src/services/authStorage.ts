import type { AuthResponse, UserProfile } from '@/types/auth';

const TOKEN_KEY = 'agendanexus.accessToken';
const EXPIRES_KEY = 'agendanexus.expiresAt';
const USER_KEY = 'agendanexus.user';

export const UNAUTHORIZED_EVENT = 'agendanexus:unauthorized';

export const authStorage = {
  save(auth: AuthResponse): void {
    localStorage.setItem(TOKEN_KEY, auth.accessToken);
    localStorage.setItem(EXPIRES_KEY, auth.expiresAt);
    localStorage.setItem(USER_KEY, JSON.stringify(auth.user));
  },

  getToken(): string | null {
    const token = localStorage.getItem(TOKEN_KEY);
    const expiresAt = localStorage.getItem(EXPIRES_KEY);

    if (!token) return null;

    if (expiresAt) {
      const expiresTime = Date.parse(expiresAt);
      if (!Number.isNaN(expiresTime) && expiresTime <= Date.now()) {
        this.clear();
        return null;
      }
    }

    return token;
  },

  getUser(): UserProfile | null {
    if (!this.getToken()) return null;

    const raw = localStorage.getItem(USER_KEY);
    if (!raw) return null;

    try {
      return JSON.parse(raw) as UserProfile;
    } catch {
      this.clear();
      return null;
    }
  },

  clear(): void {
    localStorage.removeItem(TOKEN_KEY);
    localStorage.removeItem(EXPIRES_KEY);
    localStorage.removeItem(USER_KEY);
  }
};
