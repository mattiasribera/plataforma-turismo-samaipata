import { Star } from 'lucide-react';
import { cn } from '@/lib/utils';

interface StarRatingProps {
  rating: number;
  size?: 'sm' | 'md' | 'lg';
  showValue?: boolean;
}

export function StarRating({ rating, size = 'md', showValue = false }: StarRatingProps) {
  const sizeClasses = {
    sm: 'w-3 h-3',
    md: 'w-4 h-4',
    lg: 'w-5 h-5',
  };

  return (
    <div className="flex items-center gap-0.5">
      {[1, 2, 3, 4, 5].map((star) => (
        <Star
          key={star}
          className={cn(
            sizeClasses[size],
            star <= rating
              ? 'fill-emerald-500 text-emerald-500'
              : 'fill-stone-200 text-stone-200 dark:fill-stone-700 dark:text-stone-700'
          )}
        />
      ))}
      {showValue && (
        <span className="ml-1 text-sm font-bold text-stone-600 dark:text-white/60">
          {rating}/5
        </span>
      )}
    </div>
  );
}
