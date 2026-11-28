'use client';

import { useState } from 'react';
import { Share2, Check } from 'lucide-react';
import { cn } from '@/lib/utils';

interface ShareButtonProps {
  title: string;
  url: string;
  text?: string;
  size?: 'sm' | 'md' | 'lg';
  variant?: 'icon' | 'pill';
  className?: string;
}

export function ShareButton({ title, url, text, size = 'md', variant = 'pill', className }: ShareButtonProps) {
  const [copied, setCopied] = useState(false);

  const fullUrl = url.startsWith('http') ? url : `${process.env.NEXT_PUBLIC_SITE_URL || ''}${url}`;
  const shareText = text || `Mira ${title} en Samaipata Turismo`;

  const handleShare = async () => {
    if (navigator.share) {
      try {
        await navigator.share({
          title: `${title} | Samaipata Turismo`,
          text: shareText,
          url: fullUrl,
        });
      } catch {
        await copyToClipboard();
      }
    } else {
      await copyToClipboard();
    }
  };

  const copyToClipboard = async () => {
    try {
      await navigator.clipboard.writeText(fullUrl);
      setCopied(true);
      setTimeout(() => setCopied(false), 2000);
    } catch {
      const textarea = document.createElement('textarea');
      textarea.value = fullUrl;
      document.body.appendChild(textarea);
      textarea.select();
      document.execCommand('copy');
      document.body.removeChild(textarea);
      setCopied(true);
      setTimeout(() => setCopied(false), 2000);
    }
  };

  const sizeClasses = {
    sm: variant === 'pill' ? 'px-3 py-1.5 text-[9px]' : 'w-8 h-8',
    md: variant === 'pill' ? 'px-4 py-2 text-[10px]' : 'w-10 h-10',
    lg: variant === 'pill' ? 'px-6 py-3 text-xs' : 'w-12 h-12',
  };

  if (variant === 'pill') {
    return (
      <button
        onClick={handleShare}
        className={cn(
          'inline-flex items-center gap-2 rounded-full font-black uppercase tracking-widest transition-all duration-300',
          sizeClasses[size],
          copied
            ? 'bg-emerald-500 text-white'
            : 'bg-emerald-50 text-emerald-600 border border-emerald-200 hover:bg-emerald-500 hover:text-white hover:border-emerald-500',
          className
        )}
      >
        {copied ? (
          <>
            <Check className="w-3.5 h-3.5" />
            ¡Copiado!
          </>
        ) : (
          <>
            <Share2 className="w-3.5 h-3.5" />
            Compartir
          </>
        )}
      </button>
    );
  }

  return (
    <button
      onClick={handleShare}
      className={cn(
        'flex items-center justify-center rounded-full bg-white/10 backdrop-blur-xl border border-white/20 transition-all duration-300 hover:bg-emerald-500 hover:border-emerald-500 hover:text-white',
        sizeClasses[size],
        copied ? 'bg-emerald-500 border-emerald-500 text-white' : 'text-white/60',
        className
      )}
      aria-label="Compartir"
    >
      {copied ? <Check className="w-4 h-4" /> : <Share2 className="w-4 h-4" />}
    </button>
  );
}
