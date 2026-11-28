import { DatoUtil } from '@/types';
import {
  Heart, Siren, Bus, Pill, Shield, Zap,
  Phone, Clock, Info
} from 'lucide-react';
import { cn } from '@/lib/utils';
import { fetchApi } from '@/lib/api-client';

const CATEGORY_CONFIG: Record<string, {
  icon: React.ElementType;
  bg: string;
  border: string;
  text: string;
  iconColor: string;
  gradient: string;
}> = {
  'Salud':             { icon: Heart,  bg: 'bg-emerald-50/60',  border: 'border-emerald-200/40', text: 'text-emerald-700', iconColor: 'text-emerald-500/[0.08]', gradient: 'from-emerald-500/10 to-transparent' },
  'Emergencia':        { icon: Siren,  bg: 'bg-red-50/60',      border: 'border-red-200/40',     text: 'text-red-700',     iconColor: 'text-red-500/[0.08]',     gradient: 'from-red-500/10 to-transparent' },
  'Transporte':        { icon: Bus,    bg: 'bg-blue-50/60',     border: 'border-blue-200/40',    text: 'text-blue-700',    iconColor: 'text-blue-500/[0.08]',    gradient: 'from-blue-500/10 to-transparent' },
  'Farmacia':          { icon: Pill,   bg: 'bg-purple-50/60',   border: 'border-purple-200/40',  text: 'text-purple-700',  iconColor: 'text-purple-500/[0.08]',  gradient: 'from-purple-500/10 to-transparent' },
  'Seguridad':         { icon: Shield, bg: 'bg-amber-50/60',    border: 'border-amber-200/40',   text: 'text-amber-700',   iconColor: 'text-amber-500/[0.08]',   gradient: 'from-amber-500/10 to-transparent' },
  'Servicios Básicos': { icon: Zap,    bg: 'bg-stone-100/60',   border: 'border-stone-200/40',   text: 'text-stone-700',   iconColor: 'text-stone-500/[0.08]',   gradient: 'from-stone-500/10 to-transparent' },
};

const DEFAULT_CONFIG = { icon: Info, bg: 'bg-stone-50/60', border: 'border-stone-200/40', text: 'text-stone-700', iconColor: 'text-stone-400/[0.08]', gradient: 'from-stone-400/10 to-transparent' };

function getConfig(categoria: string) {
  return CATEGORY_CONFIG[categoria] ?? DEFAULT_CONFIG;
}

function BentoCell({ 
  datos, 
  categoria, 
  span = 'col-span-1',
}: { 
  datos: DatoUtil[]; 
  categoria: string; 
  span?: string;
}) {
  const config = getConfig(categoria);
  const Icon = config.icon;

  return (
    <div className={cn(
      span,
      'relative overflow-hidden rounded-3xl p-6',
      'bg-white/30 backdrop-blur-xl border',
      config.border,
      'transition-all duration-300 hover:bg-white/50 hover:-translate-y-1 hover:shadow-xl',
      'group'
    )}>
      <div className={cn('absolute top-0 right-0 w-32 h-32 bg-gradient-to-bl rounded-bl-full', config.gradient)} />
      
      <Icon className={cn(
        'absolute -bottom-4 -right-4 w-32 h-32 transition-transform duration-500 group-hover:scale-110 group-hover:rotate-6',
        config.iconColor
      )} strokeWidth={1.2} />

      <div className="relative z-10 space-y-3">
        <div className="flex items-center gap-2">
          <div className={cn('p-2 rounded-xl', config.bg)}>
            <Icon className={cn('w-5 h-5', config.text)} strokeWidth={2} />
          </div>
          <h3 className={cn('text-sm font-black uppercase tracking-widest', config.text)}>
            {categoria}
          </h3>
        </div>

        <div className="space-y-2.5 pt-1">
          {datos.map((dato) => (
            <div key={dato.id} className="flex items-start gap-2.5">
              {dato.icono && (
                <span className="text-base leading-none mt-0.5 shrink-0">{dato.icono}</span>
              )}
              <div className="min-w-0">
                <p className="text-sm font-bold text-stone-800 leading-tight">{dato.titulo}</p>
                {dato.valor && (
                  <p className="text-xs font-semibold text-stone-500 mt-0.5 flex items-center gap-1">
                    <Phone className="w-3 h-3 shrink-0" />
                    {dato.valor}
                  </p>
                )}
                {dato.descripcion && (
                  <p className="text-xs text-stone-500 mt-0.5 line-clamp-2">{dato.descripcion}</p>
                )}
              </div>
            </div>
          ))}
        </div>
      </div>
    </div>
  );
}

async function getDatosUtiles(): Promise<{ data: DatoUtil[] }> {
  const apiUrl = process.env.API_BASE_URL;
  try {
    const res = await fetchApi(`${apiUrl}/datosutiles`, { cache: 'no-store' });
    if (!res.ok) return { data: [] };
    const json = await res.json();
    let data = [];
    if (Array.isArray(json)) {
      data = json;
    } else if (json && json.items) {
      data = json.items;
    }
    return { data };
  } catch {
    return { data: [] };
  }
}

export default async function BentoGrid() {
  const { data: datos } = await getDatosUtiles();

  if (!datos || datos.length === 0) {
    return null;
  }

  const grouped: Record<string, DatoUtil[]> = {};
  for (const dato of datos) {
    if (!grouped[dato.categoria]) grouped[dato.categoria] = [];
    grouped[dato.categoria].push(dato);
  }

  const categorias = Object.keys(grouped);

  const getSpan = (index: number, total: number): string => {
    if (total <= 2) return 'col-span-1 md:col-span-1';
    if (index === 0) return 'col-span-1 md:col-span-2';
    if (index === total - 1 && total % 2 === 0) return 'col-span-1 md:col-span-2';
    return 'col-span-1';
  };

  return (
    <section className="space-y-10 animate-fade-in-up relative z-20">
      <div className="space-y-4">
        <div className="flex items-center gap-2 text-emerald-600 font-bold uppercase tracking-widest text-sm">
          <Clock className="w-5 h-5 text-emerald-500" />
          <span>Info Práctica</span>
        </div>
        <h2 className="font-display font-black text-stone-900 leading-tight tracking-tight" style={{ fontSize: 'var(--text-display)' }}>
          Guía Rápida del <span className="text-emerald-700">Viajero</span>
        </h2>
        <p className="text-lg text-stone-600 max-w-2xl leading-relaxed font-medium">
          Todo lo que necesitas saber a tu alcance. Emergencias, transporte, farmacias y más.
        </p>
      </div>

      <div className="grid grid-cols-1 md:grid-cols-3 gap-5">
        {categorias.map((cat, index) => (
          <BentoCell
            key={cat}
            datos={grouped[cat]}
            categoria={cat}
            span={getSpan(index, categorias.length)}
          />
        ))}
      </div>
    </section>
  );
}
