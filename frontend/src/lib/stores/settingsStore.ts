"use client";

import { create } from "zustand";
import { settingsApi } from "@/lib/api/settings";

interface SettingsState {
  aiModeEnabled: boolean;
  isLoading:     boolean;
  fetchSettings: () => Promise<void>;
  setAiMode:     (enabled: boolean) => Promise<void>;
}

export const useSettingsStore = create<SettingsState>()((set) => ({
  aiModeEnabled: false,
  isLoading:     false,

  fetchSettings: async () => {
    set({ isLoading: true });
    try {
      const data = await settingsApi.getPlatform();
      set({ aiModeEnabled: data.aiModeEnabled });
    } catch {
      // Silently ignore — AI mode stays false on network error
    } finally {
      set({ isLoading: false });
    }
  },

  setAiMode: async (enabled: boolean) => {
    set({ isLoading: true });
    try {
      const data = await settingsApi.patchPlatform({ aiModeEnabled: enabled });
      set({ aiModeEnabled: data.aiModeEnabled });
    } finally {
      set({ isLoading: false });
    }
  },
}));
