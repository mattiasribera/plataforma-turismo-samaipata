import axios, { type AxiosInstance, type InternalAxiosRequestConfig } from 'axios';
import axiosRetry from 'axios-retry';
import { useAuthStore } from './useAuthStore';
import { useUIStore } from '../../store/useUIStore';
import { getBaseUrl } from './config';
import type { ApiErrorResponse } from '../../types';

declare module 'axios' {
  interface AxiosError {
    apiError?: ApiErrorResponse;
  }
}

const REQUEST_TIMEOUT = 15_000;
const MAX_RETRIES = 2;
const LOADING_SAFETY_TIMEOUT = 600_000;
const LOGIN_PATH = '/login';
const AUTH_ENDPOINTS = ['/auth/login', '/auth/logout'];

function isAuthEndpoint(url: string | undefined): boolean {
  if (!url) return false;
  return AUTH_ENDPOINTS.some((endpoint) => url.endsWith(endpoint));
}

const apiClient: AxiosInstance = axios.create({
  headers: { 'Content-Type': 'application/json' },
  timeout: REQUEST_TIMEOUT,
  withCredentials: true,
});

axiosRetry(apiClient, {
  retries: MAX_RETRIES,
  retryDelay: axiosRetry.exponentialDelay,
  retryCondition: (error) =>
    axiosRetry.isNetworkOrIdempotentRequestError(error) ||
    error.code === 'ECONNABORTED',
});

let loadingCounter = 0;
let loadingSafetyTimer: ReturnType<typeof setTimeout> | null = null;

function resetLoadingSafety() {
  if (loadingSafetyTimer) clearTimeout(loadingSafetyTimer);
  if (loadingCounter > 0) {
    loadingSafetyTimer = setTimeout(() => {
      loadingCounter = 0;
      useUIStore.getState().setLoading(false);
    }, LOADING_SAFETY_TIMEOUT);
  }
}

apiClient.interceptors.request.use(
  (config: InternalAxiosRequestConfig) => {
    // Resolve base URL at request time (runtime config > env var > default)
    config.baseURL = getBaseUrl();

    loadingCounter++;
    useUIStore.getState().setLoading(true);
    resetLoadingSafety();

    return config;
  },
  (error) => Promise.reject(error)
);

apiClient.interceptors.response.use(
  (response) => {
    loadingCounter = Math.max(0, loadingCounter - 1);
    if (loadingCounter === 0) {
      useUIStore.getState().setLoading(false);
      if (loadingSafetyTimer) {
        clearTimeout(loadingSafetyTimer);
        loadingSafetyTimer = null;
      }
    }
    return response.data;
  },
  async (error) => {
    loadingCounter = Math.max(0, loadingCounter - 1);
    if (loadingCounter === 0) {
      useUIStore.getState().setLoading(false);
      if (loadingSafetyTimer) {
        clearTimeout(loadingSafetyTimer);
        loadingSafetyTimer = null;
      }
    }

    const status = error.response?.status;
    const data = error.response?.data;

    if (status === 400 && data && typeof data === 'object') {
      const apiError: ApiErrorResponse = {
        title: data.title || 'Error de validación',
        status: 400,
        errors: data.errors || undefined,
        type: data.type,
        traceId: data.traceId,
      };
      error.apiError = apiError;
    }

    if (status === 401 && !isAuthEndpoint(error.config?.url)) {
      // Expired or invalid session: clear local state and send the user to the
      // login page with a visible notice. Login/logout failures are handled by
      // their callers, and we never redirect while already on /login.
      useAuthStore.getState().logout();
      if (window.location.pathname !== LOGIN_PATH) {
        window.location.href = `${LOGIN_PATH}?expired=1`;
      }
    }

    return Promise.reject(error);
  }
);

export default apiClient;
