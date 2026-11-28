export function CatalogGridSkeleton() {
  return (
    <div className="columns-1 sm:columns-2 lg:columns-3 gap-6 space-y-6">
      {Array.from({ length: 6 }).map((_, i) => {
        const heights = ['h-64', 'h-80', 'h-72', 'h-96', 'h-68', 'h-84'];
        return (
          <div
            key={i}
            className={`relative w-full rounded-card-2xl overflow-hidden break-inside-avoid mb-6 ${heights[i % heights.length]} animate-pulse bg-stone-200 dark:bg-stone-800`}
          >
            <div className="absolute top-5 left-5 z-20">
              <div className="w-20 h-5 rounded-full bg-stone-300 dark:bg-stone-700" />
            </div>
            <div className="absolute bottom-5 left-5 right-5 space-y-2">
              <div className="w-3/4 h-6 rounded-lg bg-stone-300 dark:bg-stone-700" />
              <div className="w-1/2 h-4 rounded-lg bg-stone-300/60 dark:bg-stone-700/60" />
            </div>
          </div>
        );
      })}
    </div>
  );
}
