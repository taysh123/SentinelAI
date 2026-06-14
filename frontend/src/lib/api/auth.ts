import type { LoginRequest, LoginResponse } from "@/types";
import { request } from "./client";

export const authApi = {
  login: (data: LoginRequest) =>
    request<LoginResponse>("/api/v1/auth/login", {
      method: "POST",
      body: JSON.stringify(data),
    }),

  // Google ID-token sign-in (acts as signup on first use). credential = Google ID token.
  google: (credential: string) =>
    request<LoginResponse>("/api/v1/auth/google", {
      method: "POST",
      body: JSON.stringify({ credential }),
    }),

  logout: () =>
    request<void>("/api/v1/auth/logout", { method: "POST" }),
};
