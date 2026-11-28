'use client';

import { useState } from 'react';
import SafeImage from '@/components/ui/SafeImage';
import { cn } from '@/lib/utils';
import { Maximize2, ChevronLeft, ChevronRight } from 'lucide-react';

interface ImageGalleryProps {
  images: string[];
  mainTitle?: string;
}

export default function ImageGallery({ images, mainTitle }: ImageGalleryProps) {
  const [activeIndex, setActiveIndex] = useState(0);

  if (!images || images.length === 0) {
    return (
      <div className="relative w-full h-full bg-stone-100 flex items-center justify-center">
        <p className="text-stone-400 font-medium tracking-tight">Sin imágenes disponibles</p>
      </div>
    );
  }


  const handleNext = () => {
    setActiveIndex((prev) => (prev + 1) % images.length);
  };

  const handlePrev = () => {
    setActiveIndex((prev) => (prev - 1 + images.length) % images.length);
  };

  return (
    <div className="flex flex-col h-full w-full gap-4 group/gallery">
      {/* Imagen Principal */}
      <div className="relative flex-1 rounded-card-2xl overflow-hidden shadow-2xl bg-stone-200 group">
                <SafeImage
                  src={images[activeIndex]}
                  alt={`${mainTitle || 'Imagen'} ${activeIndex + 1}`}
                  fill
                  className="object-cover transition-all duration-300 group-hover:scale-105"
                  sizes="100px"
                />
        
        {/* Controles Overlay */}
        <div className="absolute inset-0 bg-gradient-to-t from-black/60 via-transparent to-transparent opacity-0 group-hover:opacity-100 transition-opacity duration-300" />
        
        {images.length > 1 && (
          <>
            <button 
              onClick={(e) => { e.preventDefault(); handlePrev(); }}
              className="absolute left-6 top-1/2 -translate-y-1/2 p-3 rounded-full bg-white/20 backdrop-blur-md text-white hover:bg-white/40 transition-all opacity-0 group-hover:opacity-100"
            >
              <ChevronLeft size={24} />
            </button>
            <button 
              onClick={(e) => { e.preventDefault(); handleNext(); }}
              className="absolute right-6 top-1/2 -translate-y-1/2 p-3 rounded-full bg-white/20 backdrop-blur-md text-white hover:bg-white/40 transition-all opacity-0 group-hover:opacity-100"
            >
              <ChevronRight size={24} />
            </button>
          </>
        )}

        <div className="absolute bottom-6 right-8 flex items-center gap-2 px-4 py-2 bg-black/30 backdrop-blur-xl rounded-full border border-white/10 text-white text-xs font-black tracking-widest uppercase">
          <Maximize2 size={12} className="text-emerald-400" />
          <span>{activeIndex + 1} / {images.length}</span>
        </div>
      </div>

      {/* Miniaturas */}
      {images.length > 1 && (
        <div className="flex gap-4 overflow-x-auto pb-2 scrollbar-none px-2">
          {images.map((_url, index) => (
            <button
              key={index}
              onClick={() => setActiveIndex(index)}
              className={cn(
                "relative flex-shrink-0 w-24 aspect-video rounded-2xl overflow-hidden border-2 transition-all p-0.5",
                activeIndex === index 
                  ? "border-emerald-500 scale-105 shadow-lg shadow-emerald-500/20" 
                  : "border-transparent opacity-60 hover:opacity-100 hover:border-stone-300"
              )}
            >
              <div className="w-full h-full relative rounded-card overflow-hidden">
        <SafeImage
          src={images[activeIndex]}
          alt={mainTitle || 'Galería de imágenes'}
          fill
          className="object-cover"
          sizes="(max-width: 768px) 100vw, 50vw"
          priority
        />
              </div>
            </button>
          ))}
        </div>
      )}
    </div>
  );
}
