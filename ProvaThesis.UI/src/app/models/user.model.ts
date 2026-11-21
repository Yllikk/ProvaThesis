export interface User {
  id: string;
  fullName: string;
  email: string;
  role: string;
  createdAt: string;
  lastLoginAt: string | null;
}

export interface AuthResponse {
  accessToken: string;
  expiresAt: string;
  user: {
    id: number;
    fullName: string;
    email: string;
    role: string;
    createdAt: string;
    lastLoginAt: string | null;
  };
}
