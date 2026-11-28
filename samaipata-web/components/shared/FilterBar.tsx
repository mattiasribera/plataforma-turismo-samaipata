'use client';

import { useState, useEffect } from 'react';
import { useRouter, useSearchParams } from 'next/navigation';
import { Search } from 'lucide-react';
import { useDebounce } from '@/hooks/use-debounce';
import { BackgroundBeams } from '@/components/ui/background-beams';

interface FilterBarProps {
  totalCount: number;
  itemTypeLabel: string; // e.g., "tesoros", "servicios"
  placeholder?: string;
}

export function FilterBar({ totalCount, itemTypeLabel, placeholder = "Buscar..." }: FilterBarProps) {
  const router = useRouter();
  const searchParams = useSearchParams();
  const currentSearch = searchParams.get('search') || '';
  
  const [searchValue, setSearchValue] = useState(currentSearch);
  const debouncedSearch = useDebounce(searchValue, 250);

  // Sincronizar con la URL cuando cambia el término debounced
  useEffect(() => {
    const params = new URLSearchParams(searchParams.toString());
    
    if (debouncedSearch) {
      params.set('search', debouncedSearch);
    } else {
      params.delete('search');
    }
    
    // Resetear a la página 1 cuando cambia la búsqueda
    params.set('page', '1');
    
    const newPathname = window.location.pathname + '?' + params.toString();
    router.push(newPathname, { scroll: false });
  }, [debouncedSearch, router, searchParams]);

  // Si la URL cambia externamente (ej: borrar filtro), sincronizar el input
  useEffect(() => {
    setSearchValue(currentSearch);
  }, [currentSearch]);

  return (
    <section className="sticky top-4 z-40 mx-auto max-w-5xl px-4 py-3 -mt-32 relative">
      <div className="absolute inset-0 bg-white/60 backdrop-blur-2xl border border-white/50 shadow-2xl shadow-stone-900/10 rounded-full overflow-hidden">
        <BackgroundBeams className="opacity-10" />
      </div>

      <div className="relative z-10 flex flex-col md:flex-row gap-6 justify-between items-center max-w-7xl mx-auto px-6">
        {/* Info de Paginación */}
        <div className="text-stone-500 text-[10px] font-bold uppercase tracking-widest hidden md:block">
          Mostrando <span className="text-emerald-600 px-1">{totalCount}</span> {itemTypeLabel}
        </div>

        {/* Búsqueda en Tiempo Real */}
        <div className="relative w-full md:w-80 group">
          <Search className="absolute left-4 top-1/2 -translate-y-1/2 w-4 h-4 text-stone-400 group-focus-within:text-emerald-500 transition-colors" />
          <input
            type="search"
            placeholder={placeholder}
            value={searchValue}
            onChange={(e) => setSearchValue(e.target.value)}
            className="h-11 w-full pl-11 pr-4 py-2 bg-white/60 backdrop-blur-sm border-2 border-white/50 rounded-full text-sm font-medium focus:bg-white focus:border-emerald-400 focus:outline-none focus:ring-4 focus:ring-emerald-500/10 transition-all shadow-sm"
          />
        </div>
      </div>
    </section>
  );
}
