"use client";
import React from "react";
import { cn } from "@/lib/utils";

export const BackgroundBeams = ({ className }: { className?: string }) => {
  return (
    <div
      className={cn(
        "absolute h-full w-full inset-0 [mask-image:radial-gradient(ellipse_at_center,transparent_20%,black)]",
        className
      )}
    >
      <div className="absolute inset-0 bg-dot-stone-300 dark:bg-dot-stone-800 [mask-image:radial-gradient(ellipse_at_center,white,transparent)]"></div>
      {/* Luz de scroll sutil */}
      <div className="absolute inset-0 opacity-30 bg-gradient-to-r from-emerald-500/20 to-transparent pointer-events-none"></div>
    </div>
  );
};
