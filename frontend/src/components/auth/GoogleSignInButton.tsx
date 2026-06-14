"use client";

import { useEffect, useRef, useState } from "react";
import Script from "next/script";

interface GoogleSignInButtonProps {
  clientId: string;
  onCredential: (credential: string) => void | Promise<void>;
  disabled?: boolean;
}

// Minimal typing for the Google Identity Services global.
interface GoogleIdApi {
  accounts: {
    id: {
      initialize: (config: {
        client_id: string;
        callback: (response: { credential: string }) => void;
      }) => void;
      renderButton: (parent: HTMLElement, options: Record<string, unknown>) => void;
    };
  };
}
declare global {
  interface Window {
    google?: GoogleIdApi;
  }
}

/**
 * Renders the official "Sign in with Google" button via Google Identity Services.
 * On success Google returns an ID token (credential) which the caller exchanges with the API.
 * Only mounted when a Client ID is configured — the platform ships no Google keys.
 */
export function GoogleSignInButton({ clientId, onCredential, disabled }: GoogleSignInButtonProps) {
  const containerRef = useRef<HTMLDivElement>(null);
  const callbackRef = useRef(onCredential);
  callbackRef.current = onCredential;
  const [scriptReady, setScriptReady] = useState(false);

  useEffect(() => {
    if (!scriptReady || !window.google || !containerRef.current) return;

    window.google.accounts.id.initialize({
      client_id: clientId,
      callback: (response) => {
        void callbackRef.current(response.credential);
      },
    });

    window.google.accounts.id.renderButton(containerRef.current, {
      type: "standard",
      theme: "filled_black",
      size: "large",
      text: "continue_with",
      shape: "rectangular",
      width: 320,
      logo_alignment: "left",
      locale: "en",
    });
  }, [scriptReady, clientId]);

  return (
    <>
      <Script
        src="https://accounts.google.com/gsi/client?hl=en"
        strategy="afterInteractive"
        onLoad={() => setScriptReady(true)}
      />
      <div
        ref={containerRef}
        className={disabled ? "pointer-events-none opacity-50" : undefined}
        aria-label="Sign in with Google"
      />
    </>
  );
}
