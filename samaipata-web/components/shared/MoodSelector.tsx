'use client';

import Marquee from "@/components/ui/marquee";
import { cn } from "@/lib/utils";
import { Mountain, Heart, Users, BookOpen, Compass } from "lucide-react";
import { motion } from "framer-motion";

export type Mood = "adventure" | "romance" | "family" | "culture" | "all";

interface MoodSelectorProps {
  activeMood: Mood;
  onMoodChange: (mood: Mood) => void;
}

const MOODS = [
  { id: "adventure" as Mood, label: "Aventura Extrema", icon: Mountain, color: "text-emerald-500", bg: "hover:bg-emerald-500/10", vibe: "vibe-adventure" },
  { id: "romance" as Mood, label: "Cita Romántica", icon: Heart, color: "text-rose-500", bg: "hover:bg-rose-500/10", vibe: "vibe-romance" },
  { id: "family" as Mood, label: "Familiar", icon: Users, color: "text-blue-500", bg: "hover:bg-blue-500/10", vibe: "vibe-family" },
  { id: "culture" as Mood, label: "Cultura Profunda", icon: BookOpen, color: "text-amber-500", bg: "hover:bg-amber-500/10", vibe: "vibe-culture" },
  { id: "all" as Mood, label: "Explorar Todo", icon: Compass, color: "text-stone-500", bg: "hover:bg-stone-500/10", vibe: "" },
];

export const MoodSelector = ({ activeMood, onMoodChange }: MoodSelectorProps) => {
  return (
    <section className="py-10 space-y-6">
      <div className="text-center space-y-2">
        <h3 className="text-sm font-black uppercase tracking-widest text-stone-500">¿Cuál es tu vibra hoy?</h3>
      </div>
      
      <Marquee pauseOnHover className="[--duration:30s] py-4">
        {MOODS.map((mood) => (
          <button
            key={mood.id}
            onClick={() => onMoodChange(mood.id)}
            className={cn(
              "flex items-center gap-3 px-8 py-4 rounded-2xl border transition-all duration-300 group relative",
              activeMood === mood.id 
                ? "bg-white border-stone-900 shadow-xl scale-105 z-10" 
                : "bg-white/50 border-white/40 backdrop-blur-sm grayscale opacity-70 hover:grayscale-0 hover:opacity-100",
              mood.bg
            )}
          >
            <mood.icon className={cn("w-6 h-6", mood.color)} />
            <span className="font-black text-stone-900 whitespace-nowrap">{mood.label}</span>
            
            {activeMood === mood.id && (
              <motion.div 
                layoutId="active-mood-glow"
                className={cn("absolute inset-0 rounded-2xl -z-10 blur-xl opacity-30", mood.color.replace('text', 'bg'))}
              />
            )}
          </button>
        ))}
      </Marquee>
    </section>
  );
};
