'use client';

import { useSearchParams, usePathname, useRouter } from 'next/navigation';
import { ChevronLeft, ChevronRight } from 'lucide-react';
import { cn } from '@/lib/utils';

interface PaginationControlsProps {
  currentPage: number;
  totalPages: number;
  hasNext: boolean;
  hasPrevious: boolean;
}

export function PaginationControls({
  currentPage,
  totalPages,
  hasNext,
  hasPrevious,
}: PaginationControlsProps) {
  const searchParams = useSearchParams();
  const pathname = usePathname();
  const router = useRouter();

  if (totalPages <= 1) return null;

  const handlePageChange = (page: number) => {
    const params = new URLSearchParams(searchParams.toString());
    params.set('page', page.toString());
    const query = params.toString();
    const url = query ? `${pathname}?${query}` : pathname;
    router.push(url, { scroll: true });
  };

  const generatePageNumbers = (): (number | string)[] => {
    const pages: (number | string)[] = [];
    const maxVisible = 5;

    if (totalPages <= maxVisible + 2) {
      for (let i = 1; i <= totalPages; i++) {
        pages.push(i);
      }
    } else {
      pages.push(1);

      if (currentPage > 3) {
        pages.push('...');
      }

      const start = Math.max(2, currentPage - 1);
      const end = Math.min(totalPages - 1, currentPage + 1);

      for (let i = start; i <= end; i++) {
        pages.push(i);
      }

      if (currentPage < totalPages - 2) {
        pages.push('...');
      }

      pages.push(totalPages);
    }

    return pages;
  };

  return (
    <nav className="flex justify-center mt-16" aria-label="Paginación">
      <div className="inline-flex items-center gap-2 p-2 bg-stone-100/80 dark:bg-white/5 backdrop-blur-xl border border-stone-200 dark:border-white/10 rounded-full">
        <button
          type="button"
          onClick={() => handlePageChange(currentPage - 1)}
          disabled={!hasPrevious}
          className="p-2.5 rounded-full text-stone-400 dark:text-white/30 hover:text-emerald-500 hover:bg-emerald-50 dark:hover:bg-emerald-500/10 disabled:opacity-20 disabled:cursor-not-allowed transition-all"
          aria-label="Página anterior"
        >
          <ChevronLeft className="w-5 h-5" />
        </button>

        <div className="flex items-center gap-1 px-2">
          {generatePageNumbers().map((page, index) =>
            typeof page === 'string' ? (
              <span
                key={`ellipsis-${index}`}
                className="w-11 h-11 flex items-center justify-center text-stone-400 dark:text-white/30 text-xs"
              >
                ...
              </span>
            ) : (
              <button
                type="button"
                key={page}
                onClick={() => handlePageChange(page)}
                className={cn(
                  'w-11 h-11 rounded-full text-xs font-black transition-all duration-300',
                  currentPage === page
                    ? 'bg-emerald-500 text-white shadow-lg shadow-emerald-500/25'
                    : 'text-stone-400 dark:text-white/30 hover:bg-emerald-50 dark:hover:bg-emerald-500/10 hover:text-emerald-500'
                )}
              >
                {page}
              </button>
            )
          )}
        </div>

        <button
          type="button"
          onClick={() => handlePageChange(currentPage + 1)}
          disabled={!hasNext}
          className="p-2.5 rounded-full text-stone-400 dark:text-white/30 hover:text-emerald-500 hover:bg-emerald-50 dark:hover:bg-emerald-500/10 disabled:opacity-20 disabled:cursor-not-allowed transition-all"
          aria-label="Página siguiente"
        >
          <ChevronRight className="w-5 h-5" />
        </button>
      </div>
    </nav>
  );
}
