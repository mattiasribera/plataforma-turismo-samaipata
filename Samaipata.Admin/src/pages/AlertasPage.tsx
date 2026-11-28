import { useState, useEffect } from 'react';
import { Layout } from '../components/Layout';
import { 
  AlertTriangle, Plus, MapPin, Loader2, XCircle,
  CloudRain, Construction, PartyPopper, Siren, HelpCircle, CheckCircle
} from 'lucide-react';
import { api } from '../services/api-client';
import { toast } from 'sonner';

// ── Configuración de tipos de alerta ──────────────────────────
const TIPOS_ALERTA = [
  { valor: 0, label: 'Camino Cerrado', emoji: '🛣️', icon: MapPin, color: 'red' },
  { valor: 1, label: 'Lluvia / Clima', emoji: '🌧️', icon: CloudRain, color: 'blue' },
  { valor: 2, label: 'Evento', emoji: '🎉', icon: PartyPopper, color: 'purple' },
  { valor: 3, label: 'Mantenimiento', emoji: '🔧', icon: Construction, color: 'yellow' },
  { valor: 4, label: 'Emergencia', emoji: '🚨', icon: Siren, color: 'red' },
  { valor: 5, label: 'Otro', emoji: '📌', icon: HelpCircle, color: 'slate' },
];

const SEVERIDADES = [
  { valor: 0, label: 'Informativa', emoji: '🔵', color: 'blue' },
  { valor: 1, label: 'Advertencia', emoji: '🟡', color: 'yellow' },
  { valor: 2, label: 'Crítica', emoji: '🔴', color: 'red' },
];

const ZONAS_COMUNES = [
  'Ruta a El Fuerte',
  'Cascada El Naranjal',
  'Cascada El Volcán',
  'Ruta a La Higuera',
  'Centro de Samaipata',
  'Zona de Viñedos',
  'Camino a Amboró',
];

// ── Tipos ──────────────────────────────────────────────────────
interface Alerta {
  id: string;
  titulo: string;
  descripcion: string;
  tipo: string;
  tipoValor: number;
  severidad: string;
  severidadValor: number;
  zonaAfectada: string | null;
  fechaInicio: string;
  fechaFin: string | null;
  activa: boolean;
  creadaPor: string;
  createdAt: string;
}

// ════════════════════════════════════════════════════════════════
// COMPONENTE PRINCIPAL
// ════════════════════════════════════════════════════════════════
export function AlertasPage() {
  const [alertas, setAlertas] = useState<Alerta[]>([]);
  const [loading, setLoading] = useState(true);
  const [mostrandoForm, setMostrandoForm] = useState(false);
  const [publicando, setPublicando] = useState(false);

  // Formulario
  const [tipo, setTipo] = useState<number | null>(null);
  const [severidad, setSeveridad] = useState<number>(1);
  const [titulo, setTitulo] = useState('');
  const [descripcion, setDescripcion] = useState('');
  const [zonaAfectada, setZonaAfectada] = useState('');

  // Cargar alertas
  useEffect(() => {
    cargarAlertas();
  }, []);

  const cargarAlertas = () => {
    setLoading(true);
    api.alertas.getAll()
      .then(data => setAlertas(data))
      .catch(() => toast.error('Error cargando alertas'))
      .finally(() => setLoading(false));
  };

  // Publicar alerta
  const handlePublicar = async () => {
    if (tipo === null) { toast.warning('Selecciona el tipo de alerta'); return; }
    if (!titulo.trim()) { toast.warning('Escribe un título'); return; }
    if (!descripcion.trim()) { toast.warning('Escribe una descripción'); return; }

    setPublicando(true);
    try {
      await api.alertas.create({
        titulo: titulo.trim(),
        descripcion: descripcion.trim(),
        tipo,
        severidad,
        zonaAfectada: zonaAfectada.trim() || undefined,
      });

      toast.success('Alerta publicada', { description: 'Visible inmediatamente en el sitio web' });

      // Reset form
      setTipo(null);
      setSeveridad(1);
      setTitulo('');
      setDescripcion('');
      setZonaAfectada('');
      setMostrandoForm(false);
      cargarAlertas();
    } catch {
      toast.error('Error al publicar alerta');
    } finally {
      setPublicando(false);
    }
  };

  // Desactivar alerta
  const handleDesactivar = async (id: string) => {
    try {
      await api.alertas.desactivar(id);
      toast.success('Alerta desactivada');
      cargarAlertas();
    } catch {
      toast.error('Error al desactivar');
    }
  };

  // Filtrar activas e inactivas
  const activas = alertas.filter(a => a.activa);
  const inactivas = alertas.filter(a => !a.activa);

  const getSeveridadEstilo = (sev: number) => {
    if (sev === 2) return { bg: 'bg-red-500/10', border: 'border-red-500/30', text: 'text-red-400', badge: 'bg-red-500/20 text-red-300' };
    if (sev === 1) return { bg: 'bg-yellow-500/10', border: 'border-yellow-500/30', text: 'text-yellow-400', badge: 'bg-yellow-500/20 text-yellow-300' };
    return { bg: 'bg-blue-500/10', border: 'border-blue-500/30', text: 'text-blue-400', badge: 'bg-blue-500/20 text-blue-300' };
  };

  return (
    <Layout>
      <div className="max-w-4xl mx-auto space-y-6">
        {/* Header */}
        <div className="flex items-center justify-between">
          <div>
            <h1 className="text-xl font-bold text-slate-100">Alertas Locales</h1>
            <p className="text-sm text-slate-400 mt-0.5">
              Avisa a los turistas sobre caminos, clima o eventos
            </p>
          </div>
          {!mostrandoForm && (
            <button
              onClick={() => setMostrandoForm(true)}
              className="flex items-center gap-2 px-4 py-2.5 bg-red-600 hover:bg-red-700 text-white text-sm font-bold rounded-xl transition-colors shadow-lg shadow-red-600/20"
            >
              <Plus size={18} />
              Publicar Alerta
            </button>
          )}
        </div>

        {/* ═══ FORMULARIO DE NUEVA ALERTA ═══════════════════════ */}
        {mostrandoForm && (
          <div className="bg-slate-800 rounded-2xl border border-slate-700 p-6 space-y-5">
            <div className="flex items-center justify-between">
              <h2 className="text-sm font-bold text-slate-200 flex items-center gap-2">
                <AlertTriangle className="h-4 w-4 text-amber-400" />
                Nueva Alerta — Diseñado para publicarse en 30 segundos
              </h2>
              <button onClick={() => setMostrandoForm(false)} className="text-slate-500 hover:text-slate-300">
                <XCircle size={20} />
              </button>
            </div>

            {/* Tipo de alerta — botones grandes */}
            <div>
              <label className="block text-xs font-semibold text-slate-400 uppercase tracking-wider mb-2">
                ¿Qué tipo de alerta es?
              </label>
              <div className="grid grid-cols-3 sm:grid-cols-6 gap-2">
                {TIPOS_ALERTA.map(t => (
                  <button
                    key={t.valor}
                    type="button"
                    onClick={() => setTipo(t.valor)}
                    className={`flex flex-col items-center gap-1.5 p-3 rounded-xl border-2 transition-all ${
                      tipo === t.valor
                        ? t.color === 'red' ? 'border-red-500 bg-red-500/10 text-red-400'
                          : t.color === 'blue' ? 'border-blue-500 bg-blue-500/10 text-blue-400'
                          : t.color === 'purple' ? 'border-purple-500 bg-purple-500/10 text-purple-400'
                          : t.color === 'yellow' ? 'border-yellow-500 bg-yellow-500/10 text-yellow-400'
                          : 'border-slate-500 bg-slate-700 text-slate-300'
                        : 'border-slate-600 text-slate-400 hover:border-slate-500'
                    }`}
                  >
                    <span className="text-xl">{t.emoji}</span>
                    <span className="text-[10px] font-medium text-center leading-tight">{t.label}</span>
                  </button>
                ))}
              </div>
            </div>

            {/* Severidad — 3 opciones */}
            <div>
              <label className="block text-xs font-semibold text-slate-400 uppercase tracking-wider mb-2">
                ¿Qué tan grave es?
              </label>
              <div className="flex gap-2">
                {SEVERIDADES.map(s => (
                  <button
                    key={s.valor}
                    type="button"
                    onClick={() => setSeveridad(s.valor)}
                    className={`flex-1 py-2.5 rounded-xl border-2 text-sm font-medium transition-all ${
                      severidad === s.valor
                        ? s.color === 'blue' ? 'border-blue-500 bg-blue-500/15 text-blue-400'
                          : s.color === 'yellow' ? 'border-yellow-500 bg-yellow-500/15 text-yellow-400'
                          : 'border-red-500 bg-red-500/15 text-red-400'
                        : 'border-slate-600 text-slate-400 hover:border-slate-500'
                    }`}
                  >
                    {s.emoji} {s.label}
                  </button>
                ))}
              </div>
            </div>

            {/* Título */}
            <div>
              <label className="block text-xs font-semibold text-slate-400 uppercase tracking-wider mb-1.5">
                Título de la alerta
              </label>
              <input
                type="text"
                value={titulo}
                onChange={e => setTitulo(e.target.value)}
                placeholder="Ej: Camino a El Fuerte cerrado por lluvia"
                maxLength={200}
                className="w-full px-4 py-2.5 bg-slate-700 border border-slate-600 rounded-xl text-sm text-slate-200 placeholder:text-slate-500 focus:outline-none focus:border-amber-500"
                autoFocus
              />
            </div>

            {/* Descripción */}
            <div>
              <label className="block text-xs font-semibold text-slate-400 uppercase tracking-wider mb-1.5">
                Descripción
              </label>
              <textarea
                value={descripcion}
                onChange={e => setDescripcion(e.target.value)}
                placeholder="Ej: El camino de tierra está intransitable debido a las lluvias de anoche. Se recomienda esperar."
                maxLength={1000}
                rows={3}
                className="w-full px-4 py-2.5 bg-slate-700 border border-slate-600 rounded-xl text-sm text-slate-200 placeholder:text-slate-500 focus:outline-none focus:border-amber-500 resize-none"
              />
              <span className="text-[10px] text-slate-500">{descripcion.length}/1000</span>
            </div>

            {/* Zona afectada */}
            <div>
              <label className="block text-xs font-semibold text-slate-400 uppercase tracking-wider mb-1.5">
                Zona afectada (opcional)
              </label>
              <div className="flex flex-wrap gap-2 mb-2">
                {ZONAS_COMUNES.map(z => (
                  <button
                    key={z}
                    type="button"
                    onClick={() => setZonaAfectada(z)}
                    className={`px-3 py-1 rounded-lg text-xs border transition-all ${
                      zonaAfectada === z
                        ? 'border-emerald-500 bg-emerald-500/15 text-emerald-400'
                        : 'border-slate-600 text-slate-400 hover:border-slate-500'
                    }`}
                  >
                    {z}
                  </button>
                ))}
              </div>
              <input
                type="text"
                value={zonaAfectada}
                onChange={e => setZonaAfectada(e.target.value)}
                placeholder="O escribe una zona personalizada"
                maxLength={200}
                className="w-full px-4 py-2 bg-slate-700 border border-slate-600 rounded-xl text-xs text-slate-200 placeholder:text-slate-500 focus:outline-none focus:border-emerald-500"
              />
            </div>

            {/* Botón publicar */}
            <button
              type="button"
              onClick={handlePublicar}
              disabled={publicando || tipo === null || !titulo.trim() || !descripcion.trim()}
              className="w-full py-3 bg-red-600 hover:bg-red-700 disabled:opacity-40 disabled:cursor-not-allowed
                text-white font-bold text-sm rounded-xl transition-colors flex items-center justify-center gap-2 shadow-lg"
            >
              {publicando ? (
                <><Loader2 className="animate-spin h-4 w-4" /> Publicando...</>
              ) : (
                <><AlertTriangle size={16} /> Publicar Alerta</>
              )}
            </button>
          </div>
        )}

        {/* ═══ ALERTAS ACTIVAS ═════════════════════════════════ */}
        <div>
          <h2 className="text-sm font-semibold text-slate-400 uppercase tracking-wider mb-3">
            Alertas activas ({activas.length})
          </h2>

          {loading && (
            <div className="flex justify-center py-8">
              <Loader2 className="animate-spin text-emerald-500" size={24} />
            </div>
          )}

          {!loading && activas.length === 0 && (
            <div className="text-center py-8 text-slate-500 text-sm">
              No hay alertas activas
            </div>
          )}

          <div className="space-y-3">
            {activas.map(alerta => {
              const estilo = getSeveridadEstilo(alerta.severidadValor);
              const tipoInfo = TIPOS_ALERTA.find(t => t.valor === alerta.tipoValor);

              return (
                <div key={alerta.id} className={`rounded-xl border p-4 ${estilo.bg} ${estilo.border}`}>
                  <div className="flex items-start justify-between gap-3">
                    <div className="flex-1 min-w-0">
                      <div className="flex items-center gap-2 flex-wrap mb-1">
                        <span className={`text-[10px] font-bold px-2 py-0.5 rounded-full ${estilo.badge}`}>
                          {alerta.severidad === 'Critica' ? 'CRÍTICA' : alerta.severidad === 'Advertencia' ? 'ADVERTENCIA' : 'INFO'}
                        </span>
                        <span className="text-xs text-slate-400">
                          {tipoInfo?.emoji} {tipoInfo?.label}
                        </span>
                      </div>
                      <h3 className="text-sm font-semibold text-slate-100">{alerta.titulo}</h3>
                      <p className="text-xs text-slate-400 mt-1">{alerta.descripcion}</p>
                      <div className="flex items-center gap-3 mt-2 text-[10px] text-slate-500">
                        {alerta.zonaAfectada && <span>📍 {alerta.zonaAfectada}</span>}
                        <span>🕐 {new Date(alerta.createdAt).toLocaleString('es-ES')}</span>
                        <span>por {alerta.creadaPor}</span>
                      </div>
                    </div>
                    <button
                      onClick={() => handleDesactivar(alerta.id)}
                      className="flex-shrink-0 flex items-center gap-1 px-3 py-1.5 bg-slate-700 hover:bg-slate-600 text-xs text-slate-300 rounded-lg transition-colors"
                    >
                      <CheckCircle size={14} /> Desactivar
                    </button>
                  </div>
                </div>
              );
            })}
          </div>
        </div>

        {/* ═══ ALERTAS HISTÓRICAS ══════════════════════════════ */}
        {inactivas.length > 0 && (
          <div>
            <h2 className="text-sm font-semibold text-slate-500 uppercase tracking-wider mb-3">
              Históricas ({inactivas.length})
            </h2>
            <div className="space-y-2">
              {inactivas.slice(0, 10).map(alerta => (
                <div key={alerta.id} className="rounded-lg border border-slate-700/50 p-3 bg-slate-800/50 opacity-60">
                  <div className="flex items-center gap-2">
                    <span className="text-xs text-slate-400">
                      {TIPOS_ALERTA.find(t => t.valor === alerta.tipoValor)?.emoji}
                    </span>
                    <span className="text-xs text-slate-300 line-through">{alerta.titulo}</span>
                    <span className="text-[10px] text-slate-500 ml-auto">
                      {new Date(alerta.createdAt).toLocaleDateString('es-ES')}
                    </span>
                  </div>
                </div>
              ))}
            </div>
          </div>
        )}
      </div>
    </Layout>
  );
}
