import { useState, useMemo } from 'react';
import { X, Search, GitMerge, AlertCircle } from 'lucide-react';
import type { Ubicacion } from '../types';

interface UbicacionMergeDialogProps {
  isOpen: boolean;
  ubicacionSource: { id: string, nombre: string } | null;
  ubicaciones: Ubicacion[];
  onMerge: (targetId: string) => void;
  onCancel: () => void;
  isLoading?: boolean;
}

export function UbicacionMergeDialog({
  isOpen,
  ubicacionSource,
  ubicaciones,
  onMerge,
  onCancel,
  isLoading = false
}: UbicacionMergeDialogProps) {
  const [searchTerm, setSearchTerm] = useState('');
  const [selectedTargetId, setSelectedTargetId] = useState<string | null>(null);

  const filteredUbicaciones = useMemo(() => {
    if (!ubicacionSource) return [];
    return ubicaciones.filter(u => 
      u.id !== ubicacionSource.id && 
      u.nombre.toLowerCase().includes(searchTerm.toLowerCase())
    );
  }, [ubicaciones, ubicacionSource, searchTerm]);

  if (!isOpen || !ubicacionSource) return null;

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center p-4">
      <div 
        className="absolute inset-0 bg-gray-900/50 backdrop-blur-sm transition-opacity"
        onClick={onCancel}
      />
      
      <div className="relative bg-white rounded-2xl shadow-xl w-full max-w-lg p-8 overflow-hidden animate-fade-in-up">
        <button 
          onClick={onCancel}
          className="absolute top-6 right-6 text-gray-400 hover:text-gray-500 transition-colors"
        >
          <X size={24} />
        </button>

        <div className="flex items-center gap-4 mb-6">
          <div className="w-12 h-12 rounded-full bg-purple-100 text-purple-600 flex items-center justify-center">
            <GitMerge size={24} />
          </div>
          <div>
            <h3 className="text-xl font-bold text-gray-900">Fusionar Ubicación</h3>
            <p className="text-sm text-gray-500">Mover registros de una ubicación a otra</p>
          </div>
        </div>

        <div className="bg-amber-50 border border-amber-200 p-4 rounded-xl mb-6 flex gap-3">
          <AlertCircle className="text-amber-600 shrink-0" size={20} />
          <p className="text-sm text-amber-800">
            ¿A qué ubicación quieres mover los registros de <strong>{ubicacionSource.nombre}</strong> antes de borrarla?
          </p>
        </div>

        <div className="relative mb-6">
          <Search className="absolute left-4 top-1/2 -translate-y-1/2 text-gray-400" size={18} />
          <input
            type="text"
            placeholder="Buscar ubicación destino..."
            className="w-full pl-11 pr-4 py-3 bg-gray-50 border border-gray-200 rounded-xl focus:ring-2 focus:ring-purple-500 focus:border-transparent transition-all outline-none"
            value={searchTerm}
            onChange={(e) => setSearchTerm(e.target.value)}
          />
        </div>

        <div className="max-h-60 overflow-y-auto mb-8 border border-gray-100 rounded-xl divide-y divide-gray-50">
          {filteredUbicaciones.length === 0 ? (
            <div className="p-8 text-center text-gray-500 italic">
              No se encontraron otras ubicaciones
            </div>
          ) : (
            filteredUbicaciones.map((u) => (
              <button
                key={u.id}
                onClick={() => setSelectedTargetId(u.id)}
                className={`w-full text-left p-4 hover:bg-purple-50 transition-colors flex items-center justify-between group ${
                  selectedTargetId === u.id ? 'bg-purple-50' : ''
                }`}
              >
                <div>
                  <p className={`font-bold transition-colors ${selectedTargetId === u.id ? 'text-purple-700' : 'text-gray-700'}`}>
                    {u.nombre}
                  </p>
                  <p className="text-xs text-gray-400">{u.direccion || 'Sin dirección'}</p>
                </div>
                <div className={`w-6 h-6 rounded-full border-2 flex items-center justify-center transition-all ${
                  selectedTargetId === u.id 
                    ? 'border-purple-600 bg-purple-600 text-white' 
                    : 'border-gray-200 group-hover:border-purple-300'
                }`}>
                  {selectedTargetId === u.id && <div className="w-2 h-2 bg-white rounded-full" />}
                </div>
              </button>
            ))
          )}
        </div>

        <div className="flex gap-4">
          <button
            onClick={onCancel}
            className="flex-1 px-6 py-3 bg-gray-50 hover:bg-gray-100 text-gray-700 font-bold rounded-xl transition-all"
            disabled={isLoading}
          >
            Cancelar
          </button>
          <button
            onClick={() => selectedTargetId && onMerge(selectedTargetId)}
            className="flex-1 px-6 py-3 bg-purple-600 hover:bg-purple-700 text-white font-bold rounded-xl shadow-lg shadow-purple-200 transition-all disabled:opacity-50 disabled:shadow-none"
            disabled={!selectedTargetId || isLoading}
          >
            {isLoading ? 'Fusionando...' : 'Confirmar Fusión'}
          </button>
        </div>
      </div>
    </div>
  );
}
