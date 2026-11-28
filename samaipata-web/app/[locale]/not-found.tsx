import { useTranslations } from 'next-intl';
import { Home, Compass, Map } from 'lucide-react';
import SafeImage from '@/components/ui/SafeImage';
import { Link } from '@/src/i18n/navigation';

export default function NotFound() {
  const t = useTranslations('NotFound');

  return (
    <div className="min-h-screen bg-stone-50 flex flex-col">
      <div className="flex-1 flex flex-col lg:flex-row items-center justify-center max-w-7xl mx-auto w-full px-4 py-12 lg:py-0 gap-12 lg:gap-24">
        
        {/* Message and navigation */}
        <div className="flex-1 text-center lg:text-left space-y-6 max-w-xl">
          <div className="inline-flex items-center gap-2 px-3 py-1 bg-amber-100 border border-amber-200 rounded-full text-amber-700 text-xs font-bold uppercase tracking-wider mb-2">
            {t('badge')}
          </div>
          
          <h1 className="text-5xl lg:text-7xl font-display font-black text-stone-900 leading-tight">
            {t('title')}
          </h1>
          
          <p className="text-lg text-stone-600 leading-relaxed font-medium">
            {t('description')}
          </p>
          
          <div className="flex flex-col sm:flex-row items-center gap-4 pt-4 lg:pt-8 w-full justify-center lg:justify-start">
            <Link 
              href="/"
              className="w-full sm:w-auto px-8 py-3.5 bg-emerald-600 hover:bg-emerald-700 text-white rounded-full font-medium transition-all hover:scale-105 active:scale-95 flex items-center justify-center gap-2 shadow-lg shadow-emerald-600/20"
            >
              <Home size={20} aria-hidden="true" />
              {t('home')}
            </Link>
            
            <Link 
              href="/atractivos"
              className="w-full sm:w-auto px-8 py-3.5 bg-white border border-stone-200 hover:border-stone-300 hover:bg-stone-50 text-stone-700 rounded-full font-medium transition-colors flex items-center justify-center gap-2"
            >
              <Compass size={20} aria-hidden="true" />
              {t('atractivos')}
            </Link>

            <Link
              href="/mapa"
              className="w-full sm:w-auto px-8 py-3.5 bg-white border border-stone-200 hover:border-stone-300 hover:bg-stone-50 text-stone-700 rounded-full font-medium transition-colors flex items-center justify-center gap-2"
            >
              <Map size={20} aria-hidden="true" />
              {t('mapa')}
            </Link>
          </div>
        </div>

        {/* Decorative image */}
        <div className="flex-1 w-full max-w-lg relative aspect-square hidden md:block">
          <div className="absolute inset-0 bg-gradient-to-tr from-emerald-100 to-amber-50 rounded-card-xl rotate-3 scale-105 opacity-50" />
          <div className="relative w-full h-full rounded-card-xl overflow-hidden shadow-2xl border-8 border-white">
            <SafeImage
              src="https://picsum.photos/seed/samaipata-lost/800/800"
              alt={t('imageAlt')}
              fill
              className="object-cover"
              sizes="(max-width: 768px) 100vw, 50vw"
            />
             <div className="absolute inset-0 bg-stone-900/10 mix-blend-overlay" />
          </div>
        </div>

      </div>
    </div>
  );
}
