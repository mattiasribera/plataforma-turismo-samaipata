import axios from "axios";

export const NGROK_HEADERS = {
  "ngrok-skip-browser-warning": "69420"
};

const apiClient = axios.create({
  baseURL: '/api',
  headers: { 
    "Content-Type": "application/json",
    ...NGROK_HEADERS
  }
});

const getBackoffDelay = (retryCount: number): number => {
  const delays = [500, 1500, 4000];
  return delays[Math.min(retryCount, delays.length - 1)];
};

apiClient.interceptors.response.use(
  (response) => response.data,
  undefined
);
apiClient.interceptors.response.use(undefined, async (err) => {
  const config = err.config;
  if (!config || !config.retry) {
    config.retry = 0;
  }
  
  const maxRetries = 3;
  
  if (config.retry >= maxRetries) {
    return Promise.reject(err);
  }
  
  config.retry += 1;
  const delay = getBackoffDelay(config.retry - 1);
  
  const delayRetry = new Promise((resolve) => {
    setTimeout(() => {
      resolve(true);
    }, delay);
  });
  
  await delayRetry;
  return apiClient(config);
});

export interface SearchResult {
  id: string;
  tipo: string;
  titulo: string;
  snippet: string;
  relevancia: number;
  slug: string;
}

export const buscarGlobal = async (query: string, limit = 10): Promise<SearchResult[]> => {
  return await apiClient.get<SearchResult[]>('/buscar', {
    params: { q: query, limit }
  }) as unknown as SearchResult[];
};
export async function fetchApi(url: string | URL, options: RequestInit = {}) {
  const headers = {
    ...options.headers,
    ...NGROK_HEADERS,
  };
  return fetch(url, { ...options, headers });
}

export default apiClient;
