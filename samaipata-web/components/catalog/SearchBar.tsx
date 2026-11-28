'use client';

import { useState, useEffect, useCallback } from 'react';
import { useSearchParams, usePathname, useRouter } from 'next/navigation';
import { Search, X } from 'lucide-react';
import { useDebounce } from '@/hooks/use-debounce';

export function SearchBar() {
  const searchParams = useSearchParams();
  const pathname = usePathname();
  const router = useRouter();

  const initialValue = searchParams.get('q') || '';
  const [searchValue, setSearchValue] = useState(initialValue);
  const debouncedValue = useDebounce(searchValue, 300);

  const updateUrl = useCallback(
    (value: string) => {
      const params = new URLSearchParams(searchParams.toString());

      if (value) {
        params.set('q', value);
      } else {
        params.delete('q');
      }

      params.set('page', '1');

      const query = params.toString();
      const url = query ? `${pathname}?${query}` : pathname;
      router.push(url, { scroll: false });
    },
    [searchParams, pathname, router]
  );

  useEffect(() => {
    if (debouncedValue !== initialValue) {
      updateUrl(debouncedValue);
    }
  }, [debouncedValue, initialValue, updateUrl]);

  useEffect(() => {
    const currentQ = searchParams.get('q') || '';
    if (currentQ !== searchValue) {
      setSearchValue(currentQ);
    }
  }, [searchParams, searchValue]);

  const handleClear = () => {
    setSearchValue('');
  };

  return (
    <div className="relative w-full md:w-96 group">
      <Search className="absolute left-4 top-1/2 -translate-y-1/2 w-4 h-4 text-stone-400 dark:text-white/25 group-focus-within:text-emerald-500 transition-colors" />
      <input
        type="search"
        value={searchValue}
        onChange={(e) => setSearchValue(e.target.value)}
        placeholder="Buscar destino..."
        className="h-12 w-full pl-11 pr-10 py-2 bg-stone-100/80 dark:bg-white/5 backdrop-blur-2xl border border-stone-200 dark:border-white/10 rounded-full text-sm font-medium text-stone-900 dark:text-white placeholder:text-stone-400 dark:placeholder:text-white/20 focus:border-emerald-500 dark:focus:border-emerald-400/30 focus:outline-none focus:ring-2 focus:ring-emerald-500/10 transition-all"
      />
      {searchValue && (
        <button
          type="button"
          onClick={handleClear}
          className="absolute right-4 top-1/2 -translate-y-1/2 text-stone-400 hover:text-stone-600 dark:text-white/25 dark:hover:text-white/50 transition-colors"
          aria-label="Limpiar búsqueda"
        >
          <X className="w-4 h-4" />
        </button>
      )}
    </div>
  );
}
