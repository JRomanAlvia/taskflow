/** Shapes from .agents/context/contracts.md — Auth API. */

export interface RegisterResponse {
  id: string;
}

export interface LoginResponse {
  token: string;
}

export interface UserProfile {
  id: string;
  username: string;
  /** ISO-8601 timestamp with offset. */
  createdAt: string;
}
