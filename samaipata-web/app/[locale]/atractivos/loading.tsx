import { CatalogGridSkeleton } from '@/components/catalog/CatalogGridSkeleton';

export default function LoadingAtractivos() {
  return (
    <div className="min-h-screen bg-white dark:bg-black">
      {/* Hero Header Skeleton */}
      <section className="pt-40 md:pt-52 pb-16 md:pb-24 px-6 md:px-16">
        <div className="max-w-[1800px] mx-auto animate-pulse">
          <div className="h-20 md:h-36 w-3/4 bg-stone-200 dark:bg-stone-800 rounded-3xl mb-4" />
          <div className="h-14 md:h-28 w-1/2 bg-stone-200 dark:bg-stone-800 rounded-3xl mb-8" />
          <div className="h-6 w-1/3 bg-stone-200 dark:bg-stone-800 rounded-full" />
        </div>
      </section>

      {/* Filter Bar Skeleton */}
      <div className="px-6 md:px-16 pb-8">
        <div className="max-w-[1800px] mx-auto flex flex-col md:flex-row gap-4 items-center justify-between">
          <div className="flex gap-2 animate-pulse">
            {[1, 2, 3, 4].map(i => (
              <div key={i} className="h-10 w-28 bg-stone-200 dark:bg-stone-800 rounded-full" />
            ))}
          </div>
          <div className="h-12 w-full md:w-80 bg-stone-200 dark:bg-stone-800 rounded-full animate-pulse" />
        </div>
      </div>

      {/* Grid Skeleton using CatalogGridSkeleton */}
      <section className="px-6 md:px-16 pb-32">
        <div className="max-w-[1800px] mx-auto">
          <CatalogGridSkeleton />
        </div>
      </section>
    </div>
  );
}
