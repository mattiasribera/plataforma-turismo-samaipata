'use client';

import { motion } from 'framer-motion';
import { User, Globe } from 'lucide-react';
import { StarRating } from './StarRating';

interface Review {
  id: string;
  nombreAutor: string;
  paisOrigen?: string | null;
  puntuacion: number;
  comentario: string;
  idioma: string;
  fechaResena: string;
}

interface ReviewCardProps {
  review: Review;
  index: number;
}

const LOCALE_NAMES: Record<string, string> = {
  es: 'Español',
  en: 'English',
  pt: 'Português',
};

function formatDate(dateStr: string): string {
  const date = new Date(dateStr);
  return date.toLocaleDateString('es-ES', {
    year: 'numeric',
    month: 'short',
    day: 'numeric',
  });
}

export function ReviewCard({ review, index }: ReviewCardProps) {
  return (
    <motion.div
      initial={{ opacity: 0, y: 20 }}
      whileInView={{ opacity: 1, y: 0 }}
      transition={{ duration: 0.5, delay: index * 0.08 }}
      viewport={{ once: true }}
      className="bg-stone-50 dark:bg-stone-900 border border-stone-100 dark:border-stone-800 p-6 md:p-8 rounded-card-lg space-y-5 shadow-xl hover:shadow-2xl transition-all duration-500 group"
    >
      <div className="flex items-start justify-between">
        <div className="flex items-center gap-4">
          <div className="w-11 h-11 rounded-full bg-stone-200 dark:bg-stone-800 flex items-center justify-center border-2 border-white dark:border-white/5 shadow-sm">
            <User className="w-5 h-5 text-stone-400 dark:text-white/30" />
          </div>
          <div>
            <h4 className="font-black text-stone-900 dark:text-white tracking-tight">
              {review.nombreAutor}
            </h4>
            <div className="flex items-center gap-3 mt-0.5">
              <p className="text-[10px] font-bold text-stone-400 dark:text-white/30 uppercase tracking-widest">
                {formatDate(review.fechaResena)}
              </p>
              {review.paisOrigen && (
                <span className="inline-flex items-center gap-1 text-[9px] font-bold text-stone-400 dark:text-white/20 uppercase tracking-wider">
                  <Globe className="w-3 h-3" />
                  {review.paisOrigen}
                </span>
              )}
            </div>
          </div>
        </div>

        <div className="flex items-center gap-2">
          <StarRating rating={review.puntuacion} size="sm" />
          <span className="text-[9px] font-black text-stone-400 dark:text-white/20 uppercase tracking-wider bg-white dark:bg-stone-800 px-2 py-0.5 rounded-full border border-stone-100 dark:border-stone-800">
            {LOCALE_NAMES[review.idioma] || review.idioma}
          </span>
        </div>
      </div>

      <p className="text-stone-600 dark:text-white/50 font-medium leading-relaxed italic">
        &quot;{review.comentario}&quot;
      </p>
    </motion.div>
  );
}
