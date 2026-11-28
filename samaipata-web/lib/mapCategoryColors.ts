export const CATEGORY_COLORS = {
  naturaleza: {
    marker: 'bg-emerald-500',
    hex: '#059669',
    glowRGB: '5, 150, 105',
    emoji: '🌿',
    label: 'Naturaleza',
  },
  patrimonio: {
    marker: 'bg-amber-700',
    hex: '#b45309',
    glowRGB: '180, 83, 9',
    emoji: '🏛️',
    label: 'Patrimonio',
  },
  'patrimonio-historia': {
    marker: 'bg-amber-700',
    hex: '#b45309',
    glowRGB: '180, 83, 9',
    emoji: '🏛️',
    label: 'Patrimonio e Historia',
  },
  'cuevas-aventura': {
    marker: 'bg-orange-500',
    hex: '#f97316',
    glowRGB: '249, 115, 22',
    emoji: '🧗',
    label: 'Aventura',
  },
  gastronomia: {
    marker: 'bg-rose-500',
    hex: '#f43f5e',
    glowRGB: '244, 63, 94',
    emoji: '🍽️',
    label: 'Gastronomía',
  },
  cafe: {
    marker: 'bg-orange-500',
    hex: '#f97316',
    glowRGB: '249, 115, 22',
    emoji: '☕',
    label: 'Café',
  },
  hospedaje: {
    marker: 'bg-amber-500',
    hex: '#f59e0b',
    glowRGB: '245, 158, 11',
    emoji: '🛏️',
    label: 'Hospedaje',
  },
  guias: {
    marker: 'bg-violet-500',
    hex: '#8b5cf6',
    glowRGB: '139, 92, 246',
    emoji: '🧭',
    label: 'Guías',
  },
  'turismo-guias': {
    marker: 'bg-violet-500',
    hex: '#8b5cf6',
    glowRGB: '139, 92, 246',
    emoji: '🧭',
    label: 'Guías Turísticos',
  },
  transporte: {
    marker: 'bg-blue-500',
    hex: '#3b82f6',
    glowRGB: '59, 130, 246',
    emoji: '🚐',
    label: 'Transporte',
  },
  default: {
    marker: 'bg-emerald-500',
    hex: '#059669',
    glowRGB: '5, 150, 105',
    emoji: '📍',
    label: 'Lugar',
  },
} as const;

export type CategorySlug = keyof typeof CATEGORY_COLORS;

export function getCategoryConfig(slug: string | null | undefined) {
  if (!slug || !(slug in CATEGORY_COLORS)) {
    return CATEGORY_COLORS.default;
  }
  return CATEGORY_COLORS[slug as CategorySlug];
}

export function getCategoryHex(slug: string | null | undefined): string {
  return getCategoryConfig(slug).hex;
}

export function getCategoryEmoji(slug: string | null | undefined): string {
  return getCategoryConfig(slug).emoji;
}
