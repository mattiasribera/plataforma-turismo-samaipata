'use client';

import { Phone, X } from 'lucide-react';
import { useState } from 'react';
import { EmergencyModal } from './EmergencyModal';

// Below md the BottomNav (~100px + safe area) is fixed at the bottom, so the FAB
// sits above it instead of covering the nav's last item.
const FAB_CLASS =
  'fixed bottom-[calc(6.75rem+var(--sai-bottom,0px))] md:bottom-6 right-6 z-[9998] w-14 h-14 rounded-full bg-red-600 hover:bg-red-700 shadow-lg flex items-center justify-center transition-all duration-300 animate-pulse';

export function EmergencyFab() {
  const [isOpen, setIsOpen] = useState(false);

  if (isOpen) {
    return (
      <>
        <button
          onClick={() => setIsOpen(false)}
          className={FAB_CLASS}
          aria-label="Cerrar emergencias"
        >
          <X className="w-6 h-6 text-white" />
        </button>
        <EmergencyModal onClose={() => setIsOpen(false)} />
      </>
    );
  }

  return (
    <button
      onClick={() => setIsOpen(true)}
      className={FAB_CLASS}
      aria-label="Emergencias"
    >
      <Phone className="w-6 h-6 text-white" />
    </button>
  );
}
