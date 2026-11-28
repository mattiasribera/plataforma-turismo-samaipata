'use client';

import { useState } from 'react';
import Image, { ImageProps } from 'next/image';
import { cn } from '@/lib/utils';
import { getMediaUrl, getCloudinaryOptimizedUrl } from '@/lib/media';

interface SafeImageProps extends Omit<ImageProps, 'src' | 'alt'> {
  src?: string | null | undefined;
  alt: string;
  fallbackSeed?: string;
  isThumbnail?: boolean;
  sizes?: string;
  priority?: boolean;
  imgWidth?: number;
  imgHeight?: number;
}

const SOLID_COLORS = [
  'var(--color-samaipata-surface-container-low)',
  'var(--color-samaipata-surface-container)',
  'var(--color-samaipata-surface-container-high)',
  'var(--color-samaipata-surface-variant)',
  'var(--color-samaipata-outline-variant)',
];

function getSolidColor(seed: string): string {
  let hash = 0;
  for (let i = 0; i < seed.length; i++) {
    hash = seed.charCodeAt(i) + ((hash << 5) - hash);
  }
  return SOLID_COLORS[Math.abs(hash) % SOLID_COLORS.length];
}

function generateBase64Placeholder(color: string): string {
  const svg = `<svg xmlns="http://www.w3.org/2000/svg" width="8" height="8"><rect fill="${color}" width="8" height="8"/></svg>`;
  return `data:image/svg+xml;base64,${Buffer.from(svg).toString('base64')}`;
}

export default function SafeImage({ 
  src, 
  alt, 
  className, 
  fill, 
  fallbackSeed, 
  isThumbnail, 
  sizes, 
  priority,
  imgWidth,
  imgHeight,
  ...props 
}: SafeImageProps) {
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState(false);
  
  const getImageUrl = (url?: string | null) => {
    return getMediaUrl(url, { isThumbnail });
  };

  const rawSrc = error ? null : getImageUrl(src);
  
  const seedString = fallbackSeed || alt || 'default-seed';
  const picsumSeed = seedString.replace(/\s+/g, '-').toLowerCase().slice(0, 30);
  const fallbackSrc = `https://picsum.photos/seed/${picsumSeed}/800/600`;
  
  const solidColor = getSolidColor(seedString);
  const blurDataURL = generateBase64Placeholder(solidColor);

  const isCloudinary = rawSrc?.includes('res.cloudinary.com');
  const finalSrc = isCloudinary && !error
    ? getCloudinaryOptimizedUrl(rawSrc!, { width: imgWidth || (isThumbnail ? 400 : 1200), height: imgHeight })
    : rawSrc;

  const handleError = () => {
    if (!error) setError(true);
  };

  const handleLoad = () => {
    setIsLoading(false);
  };

  return (
    <div className={cn("relative w-full h-full", fill && "inset-0", className)}>
      {isLoading && (
        <div
          className="absolute inset-0 overflow-hidden"
          style={{ backgroundColor: solidColor }}
        >
          <div className="absolute inset-0 animate-shimmer bg-gradient-to-r from-transparent via-white/10 to-transparent" />
        </div>
      )}
      
      {finalSrc || error ? (
        <Image
          src={error ? fallbackSrc : finalSrc!}
          alt={alt}
          fill={fill}
          priority={priority}
          className={cn(
            "object-cover transition-opacity duration-300",
            isLoading ? "opacity-0" : "opacity-100"
          )}
          onError={handleError}
          onLoad={handleLoad}
          placeholder="blur"
          blurDataURL={blurDataURL}
          sizes={sizes || "(max-width: 768px) 100vw, (max-width: 1200px) 50vw, 33vw"}
          {...props}
        />
      ) : (
        <div className="absolute inset-0 bg-stone-100 dark:bg-stone-800 flex items-center justify-center">
          <span className="text-stone-400 dark:text-stone-500 text-xs">{alt}</span>
        </div>
      )}
    </div>
  );
}
