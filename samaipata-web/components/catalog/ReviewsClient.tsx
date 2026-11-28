'use client';

import { useState, useEffect } from 'react';
import { ResenaResponseDto, PagedResult } from '@/types';
import { ReviewCard } from './ReviewCard';
import { StarRating } from './StarRating';
import { motion } from 'framer-motion';
import { Loader2 } from 'lucide-react';
import { EmptyState } from '@/components/ui/empty-state';
import apiClient from '@/lib/api-client';

interface ReviewsClientProps {
  atractivoId: string;
  initialData: PagedResult<ResenaResponseDto>;
}

export function ReviewsClient({ atractivoId, initialData }: ReviewsClientProps) {
  const [data, setData] = useState<PagedResult<ResenaResponseDto>>(initialData);
  const [isLoading, setIsLoading] = useState(false);

  useEffect(() => {
    setData(initialData);
  }, [initialData]);

  const handleLoadMore = async () => {
    if (isLoading || !data.metadata.hasNext) return;

    setIsLoading(true);
    try {
      const nextPage = data.metadata.currentPage + 1;
      const response = await apiClient.get<PagedResult<ResenaResponseDto>>(
        `/atractivos/${atractivoId}/resenas?page=${nextPage}&pageSize=6`
      );
      setData({
        items: [...data.items, ...response.data.items],
        metadata: response.data.metadata,
      });
    } catch {
      // Silently fail
    } finally {
      setIsLoading(false);
    }
  };

  const { items, metadata } = data;

  if (items.length === 0) {
    return (
      <div className="space-y-8">
        <h3 className="text-3xl font-black text-stone-900 dark:text-white tracking-tighter">
          Reseñas de Visitantes
        </h3>
        <EmptyState
          variant="default"
          title="Aún no hay reseñas"
          description="¡Sé el primero en compartir tu experiencia!"
          className="bg-stone-50 dark:bg-stone-900 rounded-card-lg border border-stone-100 dark:border-stone-800"
        />
      </div>
    );
  }

  const averageRating = items.length > 0
    ? items.reduce((sum, r) => sum + r.puntuacion, 0) / items.length
    : 0;

  return (
    <div className="space-y-10">
      {/* Header */}
      <div className="flex flex-col md:flex-row md:items-end justify-between gap-6">
        <div className="space-y-3">
          <h3 className="text-3xl md:text-4xl font-black text-stone-900 dark:text-white tracking-tighter">
            Reseñas de Visitantes
          </h3>
          <div className="flex items-center gap-4">
            <div className="text-4xl font-black text-stone-900 dark:text-white tracking-tighter">
              {averageRating.toFixed(1)} <span className="text-lg text-stone-400 dark:text-white/30 font-bold">/ 5</span>
            </div>
            <StarRating rating={Math.round(averageRating)} size="lg" />
          </div>
          <p className="text-xs font-bold text-stone-400 dark:text-white/20 uppercase tracking-widest">
            {metadata.totalCount} {metadata.totalCount === 1 ? 'reseña' : 'reseñas'}
          </p>
        </div>
      </div>

      {/* Reviews Grid */}
      <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
        {items.map((review, index) => (
          <ReviewCard key={review.id} review={review} index={index} />
        ))}
      </div>

      {/* Load More */}
      {metadata.hasNext && (
        <div className="flex justify-center pt-4">
          <motion.button
            onClick={handleLoadMore}
            disabled={isLoading}
            whileHover={{ scale: isLoading ? 1 : 1.02 }}
            whileTap={{ scale: isLoading ? 1 : 0.98 }}
            className="inline-flex items-center gap-3 bg-stone-900 dark:bg-white dark:text-stone-900 text-white px-8 py-3.5 rounded-full text-[10px] font-black uppercase tracking-widest hover:bg-emerald-600 dark:hover:bg-emerald-400 hover:text-white dark:hover:text-stone-900 transition-all duration-300 disabled:opacity-50 disabled:cursor-not-allowed shadow-lg"
          >
            {isLoading ? (
              <>
                <Loader2 className="w-4 h-4 animate-spin" />
                Cargando...
              </>
            ) : (
              `Cargar más (${metadata.totalCount - items.length} restantes)`
            )}
          </motion.button>
        </div>
      )}
    </div>
  );
}
