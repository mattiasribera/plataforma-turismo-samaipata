'use client';

import { useSearchParams, usePathname, useRouter } from 'next/navigation';
import { Compass, Trees, Landmark, Zap, Mountain, Droplets, Camera } from 'lucide-react';
import { cn } from '@/lib/utils';

interface Category {
  id: string | null;
  label: string;
  icon: typeof Compass;
}

const CATEGORIES: Category[] = [
  { id: null, label: 'Todo', icon: Compass },
  { id: 'naturaleza', label: 'Naturaleza', icon: Trees },
  { id: 'arqueologia', label: 'Arqueología', icon: Landmark },
  { id: 'aventura', label: 'Aventura', icon: Zap },
  { id: 'miradores', label: 'Miradores', icon: Mountain },
  { id: 'cascadas', label: 'Cascadas', icon: Droplets },
  { id: 'fotografia', label: 'Fotografía', icon: Camera },
];

export function CategoryPills() {
  const searchParams = useSearchParams();
  const pathname = usePathname();
  const router = useRouter();

  const activeCategoryId = searchParams.get('categoriaId');

  const handleSelect = (categoryId: string | null) => {
    const params = new URLSearchParams(searchParams.toString());

    if (categoryId) {
      params.set('categoriaId', categoryId);
    } else {
      params.delete('categoriaId');
    }

    params.set('page', '1');

    const query = params.toString();
    const url = query ? `${pathname}?${query}` : pathname;
    router.push(url);
  };

  return (
    <div className="inline-flex items-center gap-2 md:gap-3 bg-stone-100/80 dark:bg-white/5 backdrop-blur-2xl border border-stone-200 dark:border-white/10 rounded-full px-2 py-2 overflow-x-auto scrollbar-hide max-w-full">
      {CATEGORIES.map((cat) => {
        const Icon = cat.icon;
        const isActive = activeCategoryId === cat.id;

        return (
          <button
            type="button"
            key={cat.id || 'all'}
            onClick={() => handleSelect(cat.id)}
            className={cn(
              'flex items-center gap-2 px-5 py-2.5 rounded-full text-[10px] font-black uppercase tracking-widest transition-all duration-300 whitespace-nowrap shrink-0',
              isActive
                ? 'bg-emerald-500 text-white shadow-lg shadow-emerald-500/25'
                : 'text-stone-400 dark:text-white/40 hover:text-stone-700 dark:hover:text-white/70'
            )}
          >
            <Icon size={14} />
            {cat.label}
          </button>
        );
      })}
    </div>
  );
}
