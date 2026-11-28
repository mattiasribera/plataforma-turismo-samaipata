export const CATEGORY_COLORS = {
  Patrimonio: {
    bg: 'bg-amber-50',
    text: 'text-amber-700',
    border: 'border-amber-200',
    color: 'hsl(var(--vibe-heritage))',
    emoji: '🏛️',
    label: 'Historia',
  },
  Naturaleza: {
    bg: 'bg-emerald-50',
    text: 'text-emerald-700',
    border: 'border-emerald-200',
    color: 'hsl(var(--vibe-nature))',
    emoji: '🌿',
    label: 'Naturaleza',
  },
  Aventura: {
    bg: 'bg-orange-50',
    text: 'text-orange-700',
    border: 'border-orange-200',
    color: 'hsl(var(--vibe-adventure-cat))',
    emoji: '🧗',
    label: 'Aventura',
  },
} as const

export const SERVICE_COLORS = {
  Hospedaje: {
    bg: 'bg-sky-50',
    text: 'text-sky-700',
    color: 'hsl(199 89% 48%)',
    emoji: '🛌',
    label: 'Hospedaje',
  },
  Gastronomía: {
    bg: 'bg-amber-50',
    text: 'text-amber-700',
    color: 'hsl(var(--vibe-heritage))',
    emoji: '🍽️',
    label: 'Gastronomía',
  },
  Artesanía: {
    bg: 'bg-orange-50',
    text: 'text-orange-700',
    color: 'hsl(var(--vibe-adventure-cat))',
    emoji: '🏺',
    label: 'Artesanía',
  },
} as const

export const ROAD_STATUS = {
  1: {
    label: 'Ruta Abierta',
    color: 'hsl(var(--road-open))',
    bgClass: 'bg-emerald-500/15',
    textClass: 'text-emerald-400',
    iconName: 'check' as const,
  },
  2: {
    label: 'Precaución',
    color: 'hsl(var(--road-caution))',
    bgClass: 'bg-amber-500/15',
    textClass: 'text-amber-400',
    iconName: 'alert' as const,
  },
  3: {
    label: 'Ruta Cerrada',
    color: 'hsl(var(--road-closed))',
    bgClass: 'bg-red-500/15',
    textClass: 'text-red-400',
    iconName: 'x' as const,
  },
} as const
