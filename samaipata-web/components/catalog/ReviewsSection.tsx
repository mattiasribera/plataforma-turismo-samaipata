import { ResenaResponseDto, PagedResult } from '@/types';
import { fetchApi } from '@/lib/api-client';
import { ReviewsClient } from './ReviewsClient';

// Server Component: must be rendered from a server parent (never imported by a 'use client' module).
const API_URL = process.env.API_INTERNAL_URL || process.env.NEXT_PUBLIC_API_URL || '';

interface ReviewsSectionProps {
  atractivoId: string;
}

async function fetchResenas(atractivoId: string): Promise<PagedResult<ResenaResponseDto>> {
  try {
    const url = new URL(`${API_URL}/atractivos/${atractivoId}/resenas`);
    url.searchParams.set('page', '1');
    url.searchParams.set('pageSize', '6');

    const response = await fetchApi(url, {
      next: { revalidate: 60 },
    });

    if (!response.ok) {
      return {
        items: [],
        metadata: { totalCount: 0, pageSize: 6, currentPage: 1, totalPages: 0, hasNext: false, hasPrevious: false },
      };
    }

    return response.json();
  } catch {
    return {
      items: [],
      metadata: { totalCount: 0, pageSize: 6, currentPage: 1, totalPages: 0, hasNext: false, hasPrevious: false },
    };
  }
}

export default async function ReviewsSection({ atractivoId }: ReviewsSectionProps) {
  const initialData = await fetchResenas(atractivoId);

  return <ReviewsClient atractivoId={atractivoId} initialData={initialData} />;
}
