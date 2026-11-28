import { fetchApi } from './api-client';

export interface PortalConfig {
  id: number;
  seoTitulo: string | null;
  seoDescripcion: string | null;
  googleAnalyticsId: string | null;
  metaPixelId: string | null;
}

export async function getPortalConfig(): Promise<PortalConfig | null> {
  const apiUrl = process.env.API_INTERNAL_URL || process.env.NEXT_PUBLIC_API_URL;
  
  try {
    const res = await fetchApi(`${apiUrl}/v1/config`, { 
      next: { revalidate: 300 } // Cache for 5 minutes
    });
    
    if (!res.ok) return null;
    
    const data = await res.json();
    return data;
  } catch {
    return null;
  }
}