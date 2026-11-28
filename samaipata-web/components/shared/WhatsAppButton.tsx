'use client';

import { useState } from 'react';
import { logger } from '@/lib/logger';
import { MessageCircle, Loader2 } from 'lucide-react';
import apiClient from '@/lib/api-client';
import { trackInteraccion } from '@/lib/api/telemetria';

// ── Props ──────────────────────────────────────────────────────
interface WhatsAppButtonProps {
  numero: string;
  nombreEntidad: string;
  tipoEntidad: 'atractivo' | 'servicio';
  entidadId: string;
  variante?: 'grande' | 'pequeno';
  className?: string;
}

// ── Tipos de respuesta ─────────────────────────────────────────
interface WhatsAppRedirectResponse {
  numero: string;
  mensaje: string;
  url: string;
  leadId: string;
}

// ════════════════════════════════════════════════════════════════
// COMPONENTE
// ════════════════════════════════════════════════════════════════
export function WhatsAppButton({
  numero,
  nombreEntidad,
  tipoEntidad,
  entidadId,
  variante = 'pequeno',
  className = '',
}: WhatsAppButtonProps) {
  const [loading, setLoading] = useState(false);

  const handleClick = async () => {
    if (!numero) return;
    setLoading(true);

    try {
      trackInteraccion(entidadId, tipoEntidad === 'atractivo' ? 'Atractivo' : 'Servicio', 'WhatsAppClick');

      // 1. Registrar el click como lead en el backend
      const { data } = await apiClient.post<WhatsAppRedirectResponse>('/leads/whatsapp-redirect', {
        numeroWhatsApp: numero,
        nombreEntidad,
        tipoEntidad,
        entidadId,
        sessionId: sessionStorage.getItem('sessionId') || undefined,
      });

      // 2. Abrir WhatsApp con el mensaje prearmado
      window.open(data.url, '_blank', 'noopener,noreferrer');
    } catch (error) {
      // Si falla el tracking, abrir WhatsApp directamente como fallback
      logger.warn('Error registrando lead, abriendo WhatsApp directamente:', error);
      const numeroLimpio = numero.replace(/[^0-9]/g, '');
      const mensaje = encodeURIComponent(
        `Hola! Vi "${nombreEntidad}" en DescubreSamaipata. ¿Podrían darme más información?`
      );
      window.open(`https://wa.me/${numeroLimpio}?text=${mensaje}`, '_blank', 'noopener,noreferrer');
    } finally {
      setLoading(false);
    }
  };

  if (variante === 'grande') {
    return (
      <button
        onClick={handleClick}
        disabled={loading || !numero}
        className={`flex items-center justify-center gap-3 w-full px-6 py-4 
          bg-brand-whatsapp hover:bg-brand-whatsapp-hover disabled:opacity-50 disabled:cursor-not-allowed
          text-white font-bold text-base rounded-2xl transition-all duration-200 
          active:scale-[0.98] ${className}`}
      >
        {loading ? (
          <Loader2 className="h-5 w-5 animate-spin" />
        ) : (
          <MessageCircle className="h-5 w-5" />
        )}
        <span>Contactar por WhatsApp</span>
        <span className="text-sm font-normal opacity-80">{numero}</span>
      </button>
    );
  }

  return (
    <button
      onClick={handleClick}
      disabled={loading || !numero}
      className={`inline-flex items-center gap-2 px-4 py-2.5 
        bg-brand-whatsapp hover:bg-brand-whatsapp-hover disabled:opacity-50 disabled:cursor-not-allowed
        text-white text-sm font-semibold rounded-xl transition-all duration-200
        active:scale-[0.97] ${className}`}
    >
      {loading ? (
        <Loader2 className="h-4 w-4 animate-spin" />
      ) : (
        <MessageCircle className="h-4 w-4" />
      )}
      WhatsApp
    </button>
  );
}
