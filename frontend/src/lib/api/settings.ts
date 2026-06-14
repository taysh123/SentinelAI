import type { PlatformSettings } from "@/types/settings";
import { request } from "./client";

export const settingsApi = {
  getPlatform: () => request<PlatformSettings>("/api/v1/settings/platform"),

  patchPlatform: (data: Partial<PlatformSettings>) =>
    request<PlatformSettings>("/api/v1/settings/platform", {
      method: "PATCH",
      body: JSON.stringify(data),
    }),
};
