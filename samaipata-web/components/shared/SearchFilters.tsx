'use client';

import { useRouter, useSearchParams } from 'next/navigation';
import { useState, useTransition } from 'react';
import { Search, X } from 'lucide-react';
import { Categoria } from '@/types';
import { Badge } from '@/components/ui/badge';

interface SearchFiltersProps {
  categorias: Categoria[];
}

export function SearchFilters({ categorias }: SearchFiltersProps) {
  const router = useRouter();
  const searchParams = useSearchParams();
  const [isPending, startTransition] = useTransition();

  const currentQuery = searchParams.get('q') || '';
  const currentCategoria = searchParams.get('categoria') || '';

  const [searchValue, setSearchValue] = useState(currentQuery);

  const updateSearchParams = (key: string, value: string | null) => {
    const params = new URLSearchParams(searchParams.toString());
    
    if (value) {
      params.set(key, value);
    } else {
      params.delete(key);
    }

    startTransition(() => {
      router.push(`?${params.toString()}`);
    });
  };

  const handleSearchSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    updateSearchParams('q', searchValue || null);
  };

  const handleCategoriaClick = (slug: string) => {
    if (currentCategoria === slug) {
      updateSearchParams('categoria', null);
    } else {
      updateSearchParams('categoria', slug);
    }
  };

  const clearFilters = () => {
    setSearchValue('');
    startTransition(() => {
      router.push('/');
    });
  };

  const hasFilters = currentQuery || currentCategoria;

  return (
    <div className="space-y-6">
      {/* Search Bar */}
      <form onSubmit={handleSearchSubmit} className="relative max-w-2xl mx-auto">
        <div className="absolute inset-y-0 left-4 flex items-center pointer-events-none">
          <Search className="w-5 h-5 text-muted-foreground" />
        </div>
        <input
          type="text"
          value={searchValue}
          onChange={(e) => setSearchValue(e.target.value)}
          placeholder="Busca por nombre o descripción..."
          className="w-full h-14 pl-14 pr-14 bg-card border border-border rounded-xl text-foreground placeholder:text-muted-foreground focus:outline-none focus:ring-2 focus:ring-primary transition-shadow"
        />
        {searchValue && (
          <button
            type="button"
            onClick={() => setSearchValue('')}
            className="absolute inset-y-0 right-4 flex items-center text-muted-foreground hover:text-foreground"
          >
            <X className="w-5 h-5" />
          </button>
        )}
      </form>

      {/* Category Pills */}
      <div className="flex flex-wrap justify-center gap-2">
        <button
          onClick={() => handleCategoriaClick('')}
          className="focus:outline-none"
        >
          <Badge
            variant={!currentCategoria ? 'default' : 'outline'}
            className={`cursor-pointer px-4 py-2 text-sm transition-all ${
              isPending ? 'opacity-50' : ''
            }`}
          >
            Todas
          </Badge>
        </button>
        
        {categorias
          .filter((c) => c.esActiva)
          .sort((a, b) => a.ordenDisplay - b.ordenDisplay)
          .map((categoria) => (
            <button
              key={categoria.id}
              onClick={() => handleCategoriaClick(categoria.slug)}
              className="focus:outline-none"
            >
              <Badge
                variant={currentCategoria === categoria.slug ? 'default' : 'outline'}
                className={`cursor-pointer px-4 py-2 text-sm transition-all ${
                  isPending ? 'opacity-50' : ''
                }`}
              >
                {categoria.nombre}
              </Badge>
            </button>
          ))}
      </div>

      {/* Active Filters Display */}
      {hasFilters && (
        <div className="flex justify-center items-center gap-3 text-sm">
          <span className="text-muted-foreground">Filtros activos:</span>
          {currentQuery && (
            <Badge variant="secondary" className="gap-1">
              Buscar: {currentQuery}
              <button onClick={() => updateSearchParams('q', null)}>
                <X className="w-3 h-3" />
              </button>
            </Badge>
          )}
          {currentCategoria && (
            <Badge variant="secondary" className="gap-1">
              {categorias.find((c) => c.slug === currentCategoria)?.nombre || currentCategoria}
              <button onClick={() => updateSearchParams('categoria', null)}>
                <X className="w-3 h-3" />
              </button>
            </Badge>
          )}
          <button
            onClick={clearFilters}
            className="text-primary hover:underline text-xs ml-2"
          >
            Limpiar todos
          </button>
        </div>
      )}
    </div>
  );
}
