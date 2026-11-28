'use client';
import { useState, useEffect } from 'react';

interface ApiConfig {
  baseUrl: string;
}

function absUrl(path: string): string {
  if (path.startsWith('http')) return path;
  const apiUrl = process.env.NEXT_PUBLIC_API_URL;
  if (apiUrl) return apiUrl.replace('/api', path);
  return typeof window !== 'undefined' ? window.location.origin + path : path;
}

const defaultConfig: ApiConfig = {
  baseUrl: process.env.NEXT_PUBLIC_API_URL || absUrl('/api'),
};

let cachedPromise: Promise<ApiConfig> | null = null;

async function fetchConfig(): Promise<ApiConfig> {
  try {
    const res = await fetch('/config/api-config.json', { cache: 'no-store' });
    if (res.ok) {
      const data = await res.json();
      return { baseUrl: data.api?.baseUrl ?? defaultConfig.baseUrl };
    }
  } catch {}
  return defaultConfig;
}

export function useApiConfig() {
  const [config, setConfig] = useState<ApiConfig | null>(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    if (!cachedPromise) cachedPromise = fetchConfig();
    cachedPromise.then((c) => {
      setConfig(c);
      setLoading(false);
    });
  }, []);

  return {
    baseUrl: config?.baseUrl ?? defaultConfig.baseUrl,
    loading,
  };
}
