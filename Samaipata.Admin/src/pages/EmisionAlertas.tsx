import { useState } from 'react';
import { Layout } from '../components/Layout';
import { Send, AlertTriangle, AlertCircle, Info, Zap } from 'lucide-react';
import { toast } from 'sonner';
import { getBaseUrl } from '../lib/api/config';
const API_URL = getBaseUrl();


const SEVERITY_CONFIG = {
  Info: { icon: Info, color: 'text-blue-400', bg: 'bg-blue-500/10', border: 'border-blue-500/30', label: 'Informativa' },
  Warning: { icon: AlertTriangle, color: 'text-amber-400', bg: 'bg-amber-500/10', border: 'border-amber-500/30', label: 'Advertencia' },
  Danger: { icon: AlertCircle, color: 'text-red-400', bg: 'bg-red-500/10', border: 'border-red-500/30', label: 'Crítica' },
};

async function broadcastAlert(data: { mensaje: string; severidad: string; titulo?: string; zonaAfectada?: string }) {
  const response = await fetch(`${API_URL}/alertas/broadcast`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    credentials: 'include',
    body: JSON.stringify(data),
  });

  if (!response.ok) {
    const err = await response.json().catch(() => ({}));
    throw new Error(err.error || 'Error al emitir alerta');
  }

  return response.json();
}

export function EmisionAlertas() {
  const [mensaje, setMensaje] = useState('');
  const [titulo, setTitulo] = useState('');
  const [severidad, setSeveridad] = useState<'Info' | 'Warning' | 'Danger'>('Info');
  const [zona, setZona] = useState('');
  const [enviando, setEnviando] = useState(false);

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!mensaje.trim()) {
      toast.error('El mensaje es obligatorio');
      return;
    }

    setEnviando(true);
    try {
      await broadcastAlert({
        mensaje: mensaje.trim(),
        severidad,
        titulo: titulo.trim() || undefined,
        zonaAfectada: zona.trim() || undefined,
      });
      toast.success('Alerta emitida a todos los turistas conectados');
      setMensaje('');
      setTitulo('');
      setZona('');
    } catch (err: unknown) {
      const errMsg = err instanceof Error ? err.message : String(err);
      toast.error(errMsg || 'Error al emitir alerta');
    } finally {
      setEnviando(false);
    }
  };

  return (
    <Layout>
      <div className="max-w-2xl mx-auto">
        <div className="mb-8">
          <h1 className="text-3xl font-bold text-slate-100 flex items-center gap-3">
            <Zap className="w-8 h-8 text-amber-400" />
            Emisión de Alertas
          </h1>
          <p className="text-slate-400 mt-1">
            Envía alertas en tiempo real a todos los turistas conectados via SignalR
          </p>
        </div>

        <form onSubmit={handleSubmit} className="space-y-6">
          {/* Severity Selector */}
          <div>
            <label className="block text-sm font-semibold text-slate-300 mb-3">
              Severidad
            </label>
            <div className="grid grid-cols-3 gap-3">
              {(Object.entries(SEVERITY_CONFIG) as [string, typeof SEVERITY_CONFIG.Info][]).map(
                ([key, config]) => {
                  const Icon = config.icon;
                  const isSelected = severidad === key;
                  return (
                    <button
                      key={key}
                      type="button"
                      onClick={() => setSeveridad(key as typeof severidad)}
                      className={`flex items-center gap-2 px-4 py-3 rounded-xl border-2 transition-all ${
                        isSelected
                          ? `${config.bg} ${config.border} ${config.color}`
                          : 'bg-slate-800 border-slate-700 text-slate-500 hover:border-slate-600'
                      }`}
                    >
                      <Icon className="w-5 h-5" />
                      <span className="text-sm font-medium">{config.label}</span>
                    </button>
                  );
                }
              )}
            </div>
          </div>

          {/* Título */}
          <div>
            <label className="block text-sm font-semibold text-slate-300 mb-2">
              Título (opcional)
            </label>
            <input
              type="text"
              value={titulo}
              onChange={(e) => setTitulo(e.target.value)}
              placeholder="Ej: Derrumbe en Bermejo"
              className="w-full px-4 py-3 bg-slate-800 border border-slate-700 rounded-xl text-slate-200 placeholder:text-slate-500 focus:border-amber-500 focus:outline-none focus:ring-1 focus:ring-amber-500/20 transition-all"
              maxLength={200}
            />
          </div>

          {/* Mensaje */}
          <div>
            <label className="block text-sm font-semibold text-slate-300 mb-2">
              Mensaje <span className="text-red-400">*</span>
            </label>
            <textarea
              value={mensaje}
              onChange={(e) => setMensaje(e.target.value)}
              placeholder="Describe la situación y las recomendaciones para los turistas..."
              rows={4}
              className="w-full px-4 py-3 bg-slate-800 border border-slate-700 rounded-xl text-slate-200 placeholder:text-slate-500 focus:border-amber-500 focus:outline-none focus:ring-1 focus:ring-amber-500/20 transition-all resize-none"
              maxLength={1000}
              required
            />
            <p className="text-xs text-slate-500 mt-1">{mensaje.length}/1000 caracteres</p>
          </div>

          {/* Zona */}
          <div>
            <label className="block text-sm font-semibold text-slate-300 mb-2">
              Zona afectada (opcional)
            </label>
            <input
              type="text"
              value={zona}
              onChange={(e) => setZona(e.target.value)}
              placeholder="Ej: Ruta a Cochabamba, Bermejo"
              className="w-full px-4 py-3 bg-slate-800 border border-slate-700 rounded-xl text-slate-200 placeholder:text-slate-500 focus:border-amber-500 focus:outline-none focus:ring-1 focus:ring-amber-500/20 transition-all"
              maxLength={200}
            />
          </div>

          {/* Preview */}
          {mensaje && (
            <div className={`p-4 rounded-xl border ${SEVERITY_CONFIG[severidad].bg} ${SEVERITY_CONFIG[severidad].border}`}>
              <p className={`text-xs font-semibold uppercase tracking-wider mb-2 ${SEVERITY_CONFIG[severidad].color}`}>
                Vista previa
              </p>
              {titulo && <p className="text-sm font-bold text-slate-200">{titulo}</p>}
              <p className="text-sm text-slate-300 mt-1">{mensaje}</p>
              {zona && <p className="text-xs text-slate-500 mt-2">📍 {zona}</p>}
            </div>
          )}

          {/* Submit */}
          <button
            type="submit"
            disabled={enviando || !mensaje.trim()}
            className="w-full flex items-center justify-center gap-2 bg-amber-500 hover:bg-amber-400 disabled:bg-slate-700 disabled:text-slate-500 text-slate-900 font-bold px-6 py-3.5 rounded-xl transition-all"
          >
            {enviando ? (
              <>
                <div className="w-4 h-4 border-2 border-slate-900/30 border-t-slate-900 rounded-full animate-spin" />
                Emitiendo...
              </>
            ) : (
              <>
                <Send className="w-4 h-4" />
                Emitir Alerta a Todos los Turistas
              </>
            )}
          </button>
        </form>
      </div>
    </Layout>
  );
}
