"use client";

import { useCategorias } from '@/hooks/useCategorias';
import { cn } from '@/lib/utils';
import { Landmark, Trees, Mountain, Bed, Utensils } from 'lucide-react';

interface Props {
  categoriaSeleccionada: string | null;
  onSelect: (slug: string | null) => void;
}

// Mapa de iconos según el slug que definiste en tu Seeder de .NET 8
const IconMap: Record<string, React.ElementType> = {
  'patrimonio-historia': Landmark,
  'naturaleza-senderismo': Trees,
  'cuevas-aventura': Mountain, // Usamos Mountain ya que Lucide no tiene 'cave' nativo
  'hospedaje': Bed,
  'gastronomia': Utensils,
};

export const CategoriaBar = ({ categoriaSeleccionada, onSelect }: Props) => {
  const { data: categorias, isLoading } = useCategorias();

  if (isLoading) return <div className="h-20 w-full animate-pulse bg-stone-100 rounded-xl" />;

  return (
    <div className="flex items-center gap-4 overflow-x-auto pb-4 scrollbar-hide">
      <button
        onClick={() => onSelect(null)}
        className={cn(
          "flex flex-col items-center min-w-[100px] p-4 rounded-2xl transition-all border",
          !categoriaSeleccionada 
            ? "bg-stone-900 text-white border-stone-900 shadow-md" 
            : "bg-white text-stone-500 border-stone-100 hover:border-stone-300"
        )}
      >
        <span className="text-xs font-bold uppercase tracking-tighter">Todos</span>
      </button>

      {categorias?.map((cat) => {
        const Icon = IconMap[cat.slug] || Mountain;
        const isActive = categoriaSeleccionada === cat.slug;

        return (
          <button
            key={cat.id}
            onClick={() => onSelect(cat.slug)}
            className={cn(
              "flex flex-col items-center min-w-[120px] p-4 rounded-2xl transition-all border gap-2",
              isActive 
                ? "bg-stone-900 text-white border-stone-900 shadow-md scale-105" 
                : "bg-white text-stone-500 border-stone-100 hover:border-stone-300"
            )}
          >
            <Icon size={20} className={isActive ? "text-amber-400" : "text-stone-400"} />
            <span className="text-xs font-bold uppercase tracking-tighter whitespace-nowrap">
              {cat.nombre}
            </span>
          </button>
        );
      })}
    </div>
  );
};