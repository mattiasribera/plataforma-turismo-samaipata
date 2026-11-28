'use client';

import { Phone, MapPin, X, AlertCircle, Building2, Shield, Pill } from 'lucide-react';
import { useEmergencias, type ContactoEmergencia } from '@/hooks/useEmergencias';
import { useState } from 'react';
import { cn } from '@/lib/utils';

interface EmergencyModalProps {
  onClose: () => void;
}

function ContactCard({ contacto }: { contacto: ContactoEmergencia }) {
  const [copied, setCopied] = useState(false);

  const handleCall = () => {
    window.location.href = `tel:${contacto.telefono}`;
  };

  const handleCopy = async () => {
    await navigator.clipboard.writeText(contacto.telefono);
    setCopied(true);
    setTimeout(() => setCopied(false), 2000);
  };

  return (
    <div className="bg-stone-800 rounded-xl p-4 border border-stone-700 hover:border-stone-600 transition-colors">
      <div className="flex items-start justify-between gap-3">
        <div className="flex-1 min-w-0">
          <h4 className="font-semibold text-white truncate">{contacto.nombre}</h4>
          {contacto.descripcion && (
            <p className="text-stone-400 text-sm mt-1 line-clamp-2">{contacto.descripcion}</p>
          )}
          {contacto.direccion && (
            <div className="flex items-center gap-1 mt-2 text-stone-500 text-xs">
              <MapPin className="w-3 h-3" />
              <span className="truncate">{contacto.direccion}</span>
            </div>
          )}
        </div>
      </div>
      
      <div className="flex gap-2 mt-4">
        <button
          onClick={handleCall}
          className="flex-1 bg-red-600 hover:bg-red-700 text-white font-medium py-2.5 px-4 rounded-lg flex items-center justify-center gap-2 transition-colors"
        >
          <Phone className="w-4 h-4" />
          Llamar
        </button>
        <button
          onClick={handleCopy}
          className="px-4 py-2.5 bg-stone-700 hover:bg-stone-600 text-stone-300 rounded-lg transition-colors"
        >
          {copied ? '✓' : contacto.telefono}
        </button>
      </div>
    </div>
  );
}

function CategorySection({ 
  title, 
  icon: Icon, 
  contacts, 
  color 
}: { 
  title: string; 
  icon: typeof Building2; 
  contacts: ContactoEmergencia[];
  color: string;
}) {
  const [isOpen, setIsOpen] = useState(true);

  if (contacts.length === 0) return null;

  return (
    <div className="mb-6">
      <button
        onClick={() => setIsOpen(!isOpen)}
        className="flex items-center gap-3 w-full text-left mb-3"
      >
        <div className={cn("p-2 rounded-lg", color)}>
          <Icon className="w-5 h-5 text-white" />
        </div>
        <h3 className="text-lg font-bold text-white flex-1">{title}</h3>
        <span className="text-stone-400 text-sm">{contacts.length}</span>
      </button>
      
      {isOpen && (
        <div className="grid gap-3">
          {contacts.map((contacto) => (
            <ContactCard key={contacto.id} contacto={contacto} />
          ))}
        </div>
      )}
    </div>
  );
}

export function EmergencyModal({ onClose }: EmergencyModalProps) {
  const { emergencias, loading, error } = useEmergencias();

  return (
    <div className="fixed inset-0 z-[9999] flex items-center justify-center p-4">
      <div className="absolute inset-0 bg-black/70 backdrop-blur-sm" onClick={onClose} />
      
      <div className="relative bg-stone-900 rounded-2xl w-full max-w-lg max-h-[85vh] overflow-hidden shadow-2xl border border-stone-700">
        <div className="sticky top-0 bg-stone-900 border-b border-stone-800 p-4 flex items-center justify-between">
          <div className="flex items-center gap-3">
            <div className="p-2 bg-red-600 rounded-lg">
              <AlertCircle className="w-5 h-5 text-white" />
            </div>
            <div>
              <h2 className="text-xl font-bold text-white">Emergencias</h2>
              <p className="text-stone-400 text-xs">Samaipata, Bolivia</p>
            </div>
          </div>
          <button
            onClick={onClose}
            className="p-2 hover:bg-stone-800 rounded-lg transition-colors"
          >
            <X className="w-5 h-5 text-stone-400" />
          </button>
        </div>

        <div className="p-4 overflow-y-auto max-h-[calc(85vh-80px)]">
          {loading && !emergencias && (
            <div className="flex flex-col items-center justify-center py-12">
              <div className="w-8 h-8 border-2 border-red-600 border-t-transparent rounded-full animate-spin" />
              <p className="text-stone-400 mt-4">Cargando contactos...</p>
            </div>
          )}

          {error && !emergencias && (
            <div className="text-center py-8">
              <AlertCircle className="w-12 h-12 text-red-500 mx-auto mb-4" />
              <p className="text-stone-300">No se pudieron cargar los contactos de emergencia</p>
              <button 
                onClick={() => window.location.reload()}
                className="mt-4 text-red-400 hover:text-red-300"
              >
                Reintentar
              </button>
            </div>
          )}

          {emergencias && (
            <>
              <CategorySection
                title="Hospitales"
                icon={Building2}
                contacts={emergencias.hospitales}
                color="bg-rose-600"
              />
              <CategorySection
                title="Policía"
                icon={Shield}
                contacts={emergencias.policia}
                color="bg-blue-600"
              />
              <CategorySection
                title="Farmacias"
                icon={Pill}
                contacts={emergencias.farmacias}
                color="bg-emerald-600"
              />
              
              {emergencias.otros.length > 0 && (
                <CategorySection
                  title="Otros"
                  icon={AlertCircle}
                  contacts={emergencias.otros}
                  color="bg-amber-600"
                />
              )}

              {emergencias.hospitales.length === 0 && 
               emergencias.policia.length === 0 && 
               emergencias.farmacias.length === 0 &&
               emergencias.otros.length === 0 && (
                <div className="text-center py-8 text-stone-400">
                  <p>No hay contactos de emergencia disponibles</p>
                </div>
              )}
            </>
          )}
        </div>

        {emergencias?.lastUpdated && (
          <div className="px-4 py-3 bg-stone-800 border-t border-stone-700 text-xs text-stone-500">
            Actualizado: {new Date(emergencias.lastUpdated).toLocaleString('es-BO')}
          </div>
        )}
      </div>
    </div>
  );
}
