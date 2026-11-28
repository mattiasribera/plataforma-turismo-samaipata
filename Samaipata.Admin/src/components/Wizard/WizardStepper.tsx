import { Check } from 'lucide-react';

interface Paso {
  numero: number;
  titulo: string;
  icono: string;
}

interface WizardStepperProps {
  pasos: Paso[];
  pasoActual: number;
}

const ICONOS: Record<string, string> = {
  basico: '📝',
  ubicacion: '📍',
  fotos: '📷',
  contacto: '📤',
};

export function WizardStepper({ pasos, pasoActual }: WizardStepperProps) {
  return (
    <div className="flex items-center justify-center gap-2 mb-8">
      {pasos.map((paso, idx) => {
        const esActual = idx === pasoActual;
        const esCompleto = idx < pasoActual;

        return (
          <div key={paso.numero} className="flex items-center gap-2">
            {/* Círculo del paso */}
            <div className={`
              flex items-center justify-center w-10 h-10 rounded-full text-sm font-bold transition-all duration-300
              ${esCompleto 
                ? 'bg-emerald-500 text-white' 
                : esActual 
                  ? 'bg-emerald-500/20 text-emerald-400 border-2 border-emerald-500' 
                  : 'bg-slate-700 text-slate-500 border border-slate-600'
              }
            `}>
              {esCompleto ? (
                <Check size={18} />
              ) : (
                <span>{ICONOS[paso.icono] || paso.numero}</span>
              )}
            </div>

            {/* Título del paso */}
            <div className={`hidden sm:block text-sm font-medium transition-colors ${
              esActual ? 'text-emerald-400' : esCompleto ? 'text-slate-300' : 'text-slate-500'
            }`}>
              {paso.titulo}
            </div>

            {/* Línea conectora */}
            {idx < pasos.length - 1 && (
              <div className={`w-8 sm:w-16 h-0.5 mx-1 transition-colors ${
                esCompleto ? 'bg-emerald-500' : 'bg-slate-700'
              }`} />
            )}
          </div>
        );
      })}
    </div>
  );
}
