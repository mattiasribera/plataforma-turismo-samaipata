'use client';

import { cn } from '@/lib/utils';
import { Link } from '@/src/i18n/navigation';
import type { ReactNode } from 'react';

interface ShimmerButtonProps {
  /** Internal, locale-agnostic path (e.g. "/atractivos"); the active locale is prefixed. */
  href?: string;
  className?: string;
  children: ReactNode;
  onClick?: () => void;
  type?: 'button' | 'submit';
  disabled?: boolean;
}

export function ShimmerButton({
  href,
  className,
  children,
  onClick,
  type = 'button',
  disabled,
}: ShimmerButtonProps) {
  const baseClasses = cn(
    'relative inline-flex items-center gap-3 px-10 sm:px-14 py-5 sm:py-6 rounded-full font-black text-base sm:text-lg',
    'overflow-hidden group transition-all duration-500 hover:scale-105 active:scale-95',
    'text-white',
    className
  );

  const content = (
    <>
      {/* Shimmer gradient overlay */}
      <span className="absolute inset-0 bg-gradient-to-r from-emerald-600 via-emerald-400 to-emerald-600 bg-[length:200%_100%] animate-shimmer" />
      {/* Hover glow */}
      <span className="absolute inset-0 opacity-0 group-hover:opacity-100 transition-opacity duration-500 bg-gradient-to-r from-emerald-500/20 via-emerald-400/20 to-emerald-500/20 blur-xl" />
      {/* Content */}
      <span className="relative z-10 flex items-center gap-3">{children}</span>
    </>
  );

  if (href) {
    return (
      <Link href={href} className={baseClasses}>
        {content}
      </Link>
    );
  }

  return (
    <button type={type} onClick={onClick} disabled={disabled} className={baseClasses}>
      {content}
    </button>
  );
}
