import type { LoginRequest, LoginResponse } from "@/types";
import { request } from "./client";

export const authApi = {
  login: (data: LoginRequest) =>
    request<LoginResponse>("/api/v1/auth/login", {
      method: "POST",
      body: JSON.stringify(data),
    }),

  logout: () =>
    request<void>("/api/v1/auth/logout", { method: "POST" }),
};
