import { fetchApi } from '@/lib/api-client';
import type { Noticia, PagedResult } from '@/types';

const apiUrl = process.env.API_INTERNAL_URL || process.env.NEXT_PUBLIC_API_URL || '';

export async function getNoticias(page = 1, pageSize = 12): Promise<PagedResult<Noticia>> {
  try {
    const url = new URL(`${apiUrl}/v1/noticias`);
    url.searchParams.set('page', page.toString());
    url.searchParams.set('pageSize', pageSize.toString());

    const res = await fetchApi(url.toString(), { next: { revalidate: 60 } });
    if (!res.ok) return { items: [], metadata: { totalCount: 0, pageSize, currentPage: 1, totalPages: 0, hasNext: false, hasPrevious: false } };
    return await res.json();
  } catch {
    return { items: [], metadata: { totalCount: 0, pageSize, currentPage: 1, totalPages: 0, hasNext: false, hasPrevious: false } };
  }
}

export async function getNoticiaBySlug(slug: string): Promise<Noticia | null> {
  try {
    const url = `${apiUrl}/v1/noticias/${slug}`;
    const res = await fetchApi(url, { next: { revalidate: 60 } });
    if (!res.ok) return null;
    return await res.json();
  } catch {
    return null;
  }
}
