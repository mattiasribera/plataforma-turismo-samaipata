import { MetadataRoute } from 'next';
import { fetchApi } from '@/lib/api-client';

const siteUrl = process.env.NEXT_PUBLIC_SITE_URL || 'https://samaipata-demo.vercel.app';
const apiUrl = process.env.NEXT_PUBLIC_API_URL;
const LOCALES = ['es', 'en', 'pt'] as const;

interface AtractivoItem {
  id: string;
  slug: string;
  nombre: string;
  updatedAt?: string;
}

interface ServicioItem {
  id: string;
  slug: string;
  nombre: string;
  updatedAt?: string;
}

async function getAllAtractivos(): Promise<AtractivoItem[]> {
  try {
    const controller = new AbortController();
    const t = setTimeout(() => controller.abort(), 8000);
    const res = await fetch(apiUrl + '/atractivos?pageSize=1000', { signal: controller.signal });
    clearTimeout(t);
    if (!res.ok) return [];
    const data = await res.json();
    return data.items || [];
  } catch {
    return [];
  }
}

async function getAllServicios(): Promise<ServicioItem[]> {
  try {
    const controller = new AbortController();
    const t = setTimeout(() => controller.abort(), 8000);
    const res = await fetch(apiUrl + '/servicios?pageSize=1000', { signal: controller.signal });
    clearTimeout(t);
    if (!res.ok) return [];
    const data = await res.json();
    return data.items || [];
  } catch {
    return [];
  }
}

export default async function sitemap(): Promise<MetadataRoute.Sitemap> {
  const [atractivos, servicios] = await Promise.all([
    getAllAtractivos(),
    getAllServicios(),
  ]);

  const now = new Date();

  // ── Static routes (replicated per locale) ─────────────────
  const staticRoutes: MetadataRoute.Sitemap = [
    ...LOCALES.map((lang) => ({
      url: `${siteUrl}/${lang}`,
      lastModified: now,
      changeFrequency: 'daily' as const,
      priority: 1.0,
      alternates: {
        languages: {
          es: `${siteUrl}/es`,
          en: `${siteUrl}/en`,
          pt: `${siteUrl}/pt`,
        },
      },
    })),
    ...LOCALES.map((lang) => ({
      url: `${siteUrl}/${lang}/atractivos`,
      lastModified: now,
      changeFrequency: 'daily' as const,
      priority: 0.9,
      alternates: {
        languages: {
          es: `${siteUrl}/es/atractivos`,
          en: `${siteUrl}/en/atractivos`,
          pt: `${siteUrl}/pt/atractivos`,
        },
      },
    })),
    ...LOCALES.map((lang) => ({
      url: `${siteUrl}/${lang}/servicios`,
      lastModified: now,
      changeFrequency: 'daily' as const,
      priority: 0.9,
      alternates: {
        languages: {
          es: `${siteUrl}/es/servicios`,
          en: `${siteUrl}/en/servicios`,
          pt: `${siteUrl}/pt/servicios`,
        },
      },
    })),
    ...LOCALES.map((lang) => ({
      url: `${siteUrl}/${lang}/mapa`,
      lastModified: now,
      changeFrequency: 'weekly' as const,
      priority: 0.7,
      alternates: {
        languages: {
          es: `${siteUrl}/es/mapa`,
          en: `${siteUrl}/en/mapa`,
          pt: `${siteUrl}/pt/mapa`,
        },
      },
    })),
    ...LOCALES.map((lang) => ({
      url: `${siteUrl}/${lang}/estado-carretera`,
      lastModified: now,
      changeFrequency: 'daily' as const,
      priority: 0.8,
      alternates: {
        languages: {
          es: `${siteUrl}/es/estado-carretera`,
          en: `${siteUrl}/en/estado-carretera`,
          pt: `${siteUrl}/pt/estado-carretera`,
        },
      },
    })),
  ];

  // ── Dynamic atractivo routes (replicated per locale) ──────
  const atractivoRoutes: MetadataRoute.Sitemap = atractivos.flatMap((a) =>
    LOCALES.map((lang) => ({
      url: `${siteUrl}/${lang}/atractivos/${a.slug}`,
      lastModified: a.updatedAt ? new Date(a.updatedAt) : now,
      changeFrequency: 'weekly' as const,
      priority: 0.8,
      alternates: {
        languages: {
          es: `${siteUrl}/es/atractivos/${a.slug}`,
          en: `${siteUrl}/en/atractivos/${a.slug}`,
          pt: `${siteUrl}/pt/atractivos/${a.slug}`,
        },
      },
    }))
  );

  // ── Dynamic servicio routes (replicated per locale) ───────
  const servicioRoutes: MetadataRoute.Sitemap = servicios.flatMap((s) =>
    LOCALES.map((lang) => ({
      url: `${siteUrl}/${lang}/servicios/${s.slug}`,
      lastModified: s.updatedAt ? new Date(s.updatedAt) : now,
      changeFrequency: 'weekly' as const,
      priority: 0.7,
      alternates: {
        languages: {
          es: `${siteUrl}/es/servicios/${s.slug}`,
          en: `${siteUrl}/en/servicios/${s.slug}`,
          pt: `${siteUrl}/pt/servicios/${s.slug}`,
        },
      },
    }))
  );

  return [...staticRoutes, ...atractivoRoutes, ...servicioRoutes];
}
