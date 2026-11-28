import { useState, useRef, useEffect } from 'react';
import { ChevronDown, Check } from 'lucide-react';

interface CustomSelectProps {
  options: { value: string | number; label: string }[];
  value?: string | number;
  onChange: (value: string | number) => void;
  placeholder?: string;
  className?: string;
  disabled?: boolean;
}

export function CustomSelect({
  options,
  value,
  onChange,
  placeholder = 'Selecciona una opción...',
  className = '',
  disabled = false,
}: CustomSelectProps) {
  const [isOpen, setIsOpen] = useState(false);
  const containerRef = useRef<HTMLDivElement>(null);

  const selectedOption = options.find((opt) => opt.value === value);

  useEffect(() => {
    const handleClickOutside = (event: MouseEvent) => {
      if (containerRef.current && !containerRef.current.contains(event.target as Node)) {
        setIsOpen(false);
      }
    };

    if (isOpen) {
      document.addEventListener('mousedown', handleClickOutside);
    }
    return () => {
      document.removeEventListener('mousedown', handleClickOutside);
    };
  }, [isOpen]);

  const handleSelect = (optionValue: string | number) => {
    onChange(optionValue);
    setIsOpen(false);
  };

  return (
    <div className={`relative w-full ${className}`} ref={containerRef}>
      <button
        type="button"
        disabled={disabled}
        onClick={() => setIsOpen(!isOpen)}
        className={`w-full flex items-center justify-between bg-slate-800/50 border border-slate-700 text-slate-200 rounded-xl px-4 py-3 focus:outline-none focus:border-emerald-500 focus:ring-1 focus:ring-emerald-500 transition-all cursor-pointer disabled:opacity-50 disabled:cursor-not-allowed ${
          isOpen ? 'border-emerald-500 ring-1 ring-emerald-500' : ''
        }`}
      >
        <span className={`block truncate ${!selectedOption ? 'text-slate-500' : 'text-slate-100 font-medium'}`}>
          {selectedOption ? selectedOption.label : placeholder}
        </span>
        <ChevronDown
          size={18}
          className={`text-slate-500 transition-transform duration-300 ${isOpen ? 'rotate-180 text-emerald-500' : ''}`}
        />
      </button>

      {isOpen && (
        <ul
          className="absolute z-50 w-full mt-2 bg-slate-800 border border-slate-700 rounded-xl shadow-2xl py-2 overflow-auto max-h-60 origin-top animate-in fade-in zoom-in-95 duration-200"
        >
          {options.length === 0 ? (
            <li className="px-4 py-3 text-sm text-slate-500 text-center italic">
              No hay opciones disponibles
            </li>
          ) : (
            options.map((option) => (
              <li
                key={option.value}
                onClick={() => handleSelect(option.value)}
                className={`flex items-center justify-between px-4 py-3 cursor-pointer transition-colors hover:bg-slate-700/80 ${
                  option.value === value ? 'bg-slate-700/50 text-emerald-400' : 'text-slate-300'
                }`}
              >
                <span className="text-sm font-medium">{option.label}</span>
                {option.value === value && <Check size={14} className="text-emerald-400" />}
              </li>
            ))
          )}
        </ul>
      )}
    </div>
  );
}
