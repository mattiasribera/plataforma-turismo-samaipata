import { useState, useEffect } from 'react';
import { Layout } from '../components/Layout';
import { useAuthStore } from '../lib/api/useAuthStore';
import {
  Save, Loader2, AlertTriangle, CheckCircle, XCircle,
  MapPin, MessageSquare, Globe,
  RefreshCw, ShieldAlert, Clock, Lock, Calendar
} from 'lucide-react';
import { toast } from 'sonner';
import { useCarreteraData, useUpdateTramos } from '../hooks/queries/useCarreteraData';
import { AbcSyncStatusPanel } from '../components/carretera/AbcSyncStatusPanel';
import { ABC_SYNC_AUTHOR, describeUpdateSource, formatSyncDate } from '../services/carreteraSyncStatus';


const TRAMOS_CONFIG: Record<string, { label: string; emoji: string; km: string }> = {
  'sc-la-guardia': { label: 'Santa Cruz → La Guardia', emoji: '🏙️', km: 'Km 0-25' },
  'la-guardia-el-torno': { label: 'La Guardia → El Torno', emoji: '🌾', km: 'Km 25-50' },
  'el-torno-angostura': { label: 'El Torno → La Angostura', emoji: '⛰️', km: 'Km 50-80' },
  'angostura-bermejo': { label: 'La Angostura → Bermejo', emoji: '⚠️', km: 'Km 80-95' },
  'bermejo-cuevas': { label: 'Bermejo → Las Cuevas', emoji: '☁️', km: 'Km 95-110' },
  'cuevas-samaipata': { label: 'Las Cuevas → Samaipata', emoji: '🏞️', km: 'Km 110-120' },
};

const ESTADOS = [
  { valor: 1, label: 'Abierto', emoji: '🟢', color: 'green', bg: 'bg-green-500/10', border: 'border-green-500', text: 'text-green-400', hover: 'hover:bg-green-500/20' },
  { valor: 2, label: 'Precaución', emoji: '🟡', color: 'yellow', bg: 'bg-yellow-500/10', border: 'border-yellow-500', text: 'text-yellow-400', hover: 'hover:bg-yellow-500/20' },
  { valor: 3, label: 'Cerrado', emoji: '🔴', color: 'red', bg: 'bg-red-500/10', border: 'border-red-500', text: 'text-red-400', hover: 'hover:bg-red-500/20' },
];

const EDIT_ROLES = ['SuperAdmin', 'JefeTransito'];

function useUserRole() {
  const rol = useAuthStore((s) => s.user?.rol);
  return rol || '';
}

function canEditRoad(rol: string): boolean {
  return EDIT_ROLES.includes(rol);
}

function isOverrideExpired(expiresAt: string | null): boolean {
  if (!expiresAt) return false;
  return new Date(expiresAt) < new Date();
}



function ToggleSwitch({ 
  checked, 
  onChange, 
  disabled = false,
  id,
}: { 
  checked: boolean; 
  onChange: (v: boolean) => void; 
  disabled?: boolean;
  id: string;
}) {
  return (
    <button
      id={id}
      type="button"
      role="switch"
      aria-checked={checked}
      disabled={disabled}
      onClick={() => onChange(!checked)}
      className={`relative inline-flex h-6 w-11 flex-shrink-0 cursor-pointer rounded-full border-2 border-transparent transition-colors duration-200 ease-in-out outline-none focus-visible:ring-2 focus-visible:ring-emerald-500 focus-visible:ring-offset-2 focus-visible:ring-offset-slate-900 disabled:opacity-50 disabled:cursor-not-allowed ${
        checked ? 'bg-amber-500' : 'bg-slate-600'
      }`}
    >
      <span
        aria-hidden="true"
        className={`pointer-events-none inline-block h-5 w-5 transform rounded-full bg-white shadow ring-0 transition duration-200 ease-in-out ${
          checked ? 'translate-x-5' : 'translate-x-0'
        }`}
      />
    </button>
  );
}

function ExpirationBadge({ expiresAt }: { expiresAt: string | null }) {
  if (!expiresAt) return null;
  const expired = isOverrideExpired(expiresAt);
  const date = new Date(expiresAt);
  return (
    <span className={`flex items-center gap-1 px-2 py-0.5 rounded-full text-[10px] font-medium border ${
      expired 
        ? 'bg-red-500/10 border-red-500/30 text-red-400' 
        : 'bg-blue-500/10 border-blue-500/30 text-blue-400'
    }`}>
      <Calendar className="w-3 h-3" />
      {expired ? 'Expirado' : `Expira ${date.toLocaleString('es-BO', { dateStyle: 'short', timeStyle: 'short' })}`}
    </span>
  );
}

export function CarreteraAdmin() {
  const userRol = useUserRole();
  const canEdit = canEditRoad(userRol);
  
  const { data, isLoading: loading, isError } = useCarreteraData();
  const updateTramos = useUpdateTramos();

  const [tramos, setTramos] = useState<{ zona: string; nivelAlerta: number; fuente?: string; mensaje?: string | null }[]>([]);
  const [mensajeGeneral, setMensajeGeneral] = useState('');
  const [tramosModificados, setTramosModificados] = useState<Set<string>>(new Set());
  
  const [manualOverrideEnabled, setManualOverrideEnabled] = useState(false);
  const [overrideExpiresAt, setOverrideExpiresAt] = useState('');
  const [overrideReason, setOverrideReason] = useState('');
  const [reasonError, setReasonError] = useState(false);
  

  useEffect(() => {
    if (data) {
      setTramos(data.tramos);
      setMensajeGeneral(data.mensajeGeneral || '');
      setManualOverrideEnabled(data.manualOverrideEnabled ?? data.actualizadoPor === 'Manual');
      setOverrideExpiresAt(data.overrideExpiresAt ? data.overrideExpiresAt.slice(0, 16) : '');
      setOverrideReason(data.overrideReason || '');
    }
  }, [data]);

  const handleTramoChange = (zona: string, nivelAlerta: number) => {
    if (!canEdit) return;
    setTramos(prev => prev.map(t => 
      t.zona === zona ? { ...t, nivelAlerta, fuente: 'manual' as const } : t
    ));
    setTramosModificados(prev => new Set(prev).add(zona));
  };

  const handleMensajeChange = (zona: string, mensaje: string) => {
    if (!canEdit) return;
    setTramos(prev => prev.map(t => 
      t.zona === zona ? { ...t, mensaje: mensaje || null } : t
    ));
    setTramosModificados(prev => new Set(prev).add(zona));
  };

  const handleGuardar = async () => {
    if (!canEdit) {
      toast.error('No tienes permisos para modificar el estado de la carretera');
      return;
    }
    
    if (manualOverrideEnabled && !overrideReason.trim()) {
      setReasonError(true);
      toast.error('El motivo del cambio manual es obligatorio');
      return;
    }
    setReasonError(false);

    try {
      const payload = {
        tramos,
        mensajeGeneral: mensajeGeneral || null,
        manualOverrideEnabled,
        overrideExpiresAt: overrideExpiresAt ? new Date(overrideExpiresAt).toISOString() : null,
        overrideReason: overrideReason.trim() || null,
      };

      await updateTramos.mutateAsync(payload as unknown as Parameters<typeof updateTramos.mutateAsync>[0]);

      setTramosModificados(new Set());

      toast.success('Estado de carretera actualizado', {
        description: 'Los cambios se publicaron en el mapa y se notificó a los usuarios',
        icon: <CheckCircle className="w-4 h-4 text-green-500" />,
      });
    } catch (error: unknown) {
      const errMsg = error instanceof Error ? error.message : String(error);
      toast.error('Error al actualizar', {
        description: errMsg || '?Problemas de conexion?',
        icon: <XCircle className="w-4 h-4 text-red-500" />,
      });
    }
  };

  const handleSyncABC = async () => {
    if (!canEdit) return;
    try {
      await updateTramos.mutateAsync({
        tramos: data?.tramos ?? [],
        mensajeGeneral: data?.mensajeGeneral ?? null,
        manualOverrideEnabled: false,
        overrideExpiresAt: null,
        overrideReason: null,
      } as unknown as Parameters<typeof updateTramos.mutateAsync>[0]);
      setTramosModificados(new Set());
      toast.success('Datos de la ABC restaurados', {
        description: 'La carretera vuelve a mostrar la información oficial de la ABC',
        icon: <RefreshCw className="w-4 h-4 text-emerald-500" />,
      });
    } catch {
      toast.error('No se pudieron restaurar los datos de la ABC');
    }
  };

  const hasOverrideChanges = 
    manualOverrideEnabled !== (data?.manualOverrideEnabled ?? data?.actualizadoPor === 'Manual') ||
    overrideExpiresAt !== (data?.overrideExpiresAt?.slice(0, 16) ?? '') ||
    overrideReason !== (data?.overrideReason ?? '');

  const overrideExpired = isOverrideExpired(data?.overrideExpiresAt ?? null);
  const lastUpdate = formatSyncDate(data?.fechaActualizacion);
  const tramosCriticos = tramos.filter(t => t.nivelAlerta >= 2).length;
  const tramosCerrados = tramos.filter(t => t.nivelAlerta === 3).length;

  if (loading && !data) {
    return (
      <Layout>
        <div className="flex items-center justify-center py-20">
          <Loader2 className="w-8 h-8 animate-spin text-emerald-500" />
          <span className="ml-3 text-slate-400">Cargando estado de carretera...</span>
        </div>
      </Layout>
    );
  }

  return (
    <Layout>
      <div className="max-w-4xl mx-auto space-y-6">
        <div className="flex items-start justify-between">
          <div>
            <h1 className="text-2xl font-bold text-slate-100 flex items-center gap-3">
              <MapPin className="w-6 h-6 text-emerald-400" />
              Estado de la carretera
            </h1>
            <p className="text-sm text-slate-400 mt-1">
              Gestiona el estado de cada tramo de la ruta Santa Cruz → Samaipata
            </p>
          </div>

          <div className="flex items-center gap-3">
            <span className="flex items-center gap-1 px-2.5 py-1 border rounded-full text-xs font-medium text-green-400 bg-green-500/10 border-green-500/30">
              <Clock className="w-3 h-3" />
              Actualización automática
            </span>

            <div className="flex items-center gap-2 text-xs">
              {tramosCerrados > 0 && (
                <span className="flex items-center gap-1 px-3 py-1.5 bg-red-500/10 border border-red-500/30 rounded-full text-red-400 font-bold">
                  <XCircle className="w-3 h-3" />
                  {tramosCerrados} cerrado{tramosCerrados > 1 ? 's' : ''}
                </span>
              )}
              {tramosCriticos > tramosCerrados && (
                <span className="flex items-center gap-1 px-3 py-1.5 bg-yellow-500/10 border border-yellow-500/30 rounded-full text-yellow-400 font-bold">
                  <AlertTriangle className="w-3 h-3" />
                  {tramosCriticos - tramosCerrados} en precaución
                </span>
              )}
            </div>
          </div>
        </div>

        {/* ── Manual status card ───────────────────────────────────────── */}
        <div className="bg-slate-800/50 border border-slate-700 rounded-xl p-5 space-y-5">
          {/* Real ABC sync status; independent of when the road data was last written. */}
          <AbcSyncStatusPanel />

          <div className="flex items-start justify-between gap-4">
            <div className="flex items-start gap-3">
              <div className="mt-0.5">
                {manualOverrideEnabled && !overrideExpired ? (
                  <span className="flex items-center gap-2 px-3 py-1.5 bg-amber-500/20 border border-amber-500/40 rounded-full text-amber-400 text-xs font-bold">
                    <ShieldAlert className="w-3 h-3" />
                    ESTADO MANUAL ACTIVO
                  </span>
                ) : manualOverrideEnabled && overrideExpired ? (
                  <span className="flex items-center gap-2 px-3 py-1.5 bg-red-500/20 border border-red-500/40 rounded-full text-red-400 text-xs font-bold">
                    <ShieldAlert className="w-3 h-3" />
                    ESTADO MANUAL VENCIDO
                  </span>
                ) : (
                  <span className="flex items-center gap-2 px-3 py-1.5 bg-slate-700/50 border border-slate-600 rounded-full text-slate-300 text-xs font-bold">
                    <Clock className="w-3 h-3" />
                    {lastUpdate
                      ? `Última actualización: ${lastUpdate} ${describeUpdateSource(data?.actualizadoPor)}`
                      : 'Sin datos de la carretera'}
                  </span>
                )}
              </div>
              {data?.overrideExpiresAt && (
                <div className="pt-1">
                  <ExpirationBadge expiresAt={data.overrideExpiresAt} />
                </div>
              )}
            </div>

            <div className="flex items-center gap-3">
              {manualOverrideEnabled && (
                <button
                  onClick={handleSyncABC}
                  disabled={!canEdit || updateTramos.isPending}
                  className="flex items-center gap-2 px-4 py-2 bg-slate-700 hover:bg-slate-600 disabled:opacity-50 disabled:cursor-not-allowed text-slate-300 text-sm font-medium rounded-lg transition-colors"
                >
                  <RefreshCw className="w-4 h-4" />
                  Volver a los datos de la ABC
                </button>
              )}
              
              {!canEdit && (
                <span className="flex items-center gap-1.5 px-3 py-1.5 bg-slate-700/50 border border-slate-600 rounded-lg text-slate-400 text-xs">
                  <Lock className="w-3 h-3" />
                  Solo SuperAdmin / JefeTransito
                </span>
              )}
            </div>
          </div>

          {/* Toggle row */}
          <div className="flex items-center justify-between py-3 px-4 bg-slate-900/50 rounded-lg border border-slate-700">
            <div>
              <p className="text-sm font-semibold text-slate-200">
                Cambiar estado manualmente
              </p>
              <p className="text-xs text-slate-500 mt-0.5">
                Los cambios manuales tienen prioridad sobre los datos de la ABC (Administradora Boliviana de Carreteras)
              </p>
            </div>
            <ToggleSwitch
              id="override-toggle"
              checked={manualOverrideEnabled}
              onChange={setManualOverrideEnabled}
              disabled={!canEdit}
            />
          </div>

          {/* Manual status fields — only visible when enabled */}
          {manualOverrideEnabled && (
            <div className="space-y-4 pl-1 border-l-2 border-amber-500/30">
              
              {/* Expiration */}
              <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <div>
                  <label className="flex items-center gap-1.5 text-xs font-semibold text-slate-300 mb-1.5">
                    <Calendar className="w-3.5 h-3.5 text-amber-400" />
                    Fecha de expiración
                    <span className="text-slate-600 font-normal">(opcional)</span>
                  </label>
                  <input
                    type="datetime-local"
                    value={overrideExpiresAt}
                    onChange={(e) => setOverrideExpiresAt(e.target.value)}
                    disabled={!canEdit}
                    className="w-full px-3 py-2 bg-slate-900 border border-slate-600 rounded-lg text-sm text-slate-200 
                      focus:outline-none focus:border-amber-500 focus:ring-1 focus:ring-amber-500/20 
                      disabled:opacity-50 disabled:cursor-not-allowed"
                  />
                  {overrideExpiresAt && (
                    <p className="text-[10px] text-slate-500 mt-1">
                      {new Date(overrideExpiresAt).toLocaleString('es-BO')}
                    </p>
                  )}
                </div>
                
                {data?.actualizadoPor && (
                  <div className="flex flex-col justify-end">
                    <p className="text-[10px] text-slate-500 mb-1">Último editor</p>
                    <p className="text-sm text-slate-300 font-medium">
                      {data.actualizadoPor === ABC_SYNC_AUTHOR ? 'Sincronización automática (ABC)' : data.actualizadoPor}
                    </p>
                  </div>
                )}
              </div>

              {/* Reason */}
              <div>
                <label className="flex items-center gap-1.5 text-xs font-semibold text-slate-300 mb-1.5">
                  <ShieldAlert className="w-3.5 h-3.5 text-amber-400" />
                  Motivo del cambio manual
                  <span className="text-amber-400 font-bold">*</span>
                </label>
                <textarea
                  value={overrideReason}
                  onChange={(e) => {
                    setOverrideReason(e.target.value);
                    if (e.target.value.trim()) setReasonError(false);
                  }}
                  disabled={!canEdit}
                  rows={3}
                  placeholder="Ej: Derrumbe reportado por vecinos en Km 86. derrumbe parcial bloquea un carril."
                  className={`w-full px-3 py-2.5 bg-slate-900 border rounded-lg text-sm text-slate-200 placeholder:text-slate-600 
                    focus:outline-none focus:ring-1 resize-none
                    disabled:opacity-50 disabled:cursor-not-allowed
                    ${reasonError 
                      ? 'border-red-500 focus:border-red-500 focus:ring-red-500/20' 
                      : 'border-slate-600 focus:border-amber-500 focus:ring-amber-500/20'
                    }`}
                />
                {reasonError && (
                  <p className="text-[10px] text-red-400 mt-1">El motivo es obligatorio cuando el estado manual está activo</p>
                )}
              </div>
            </div>
          )}

          {!canEdit && (
            <p className="text-xs text-slate-500">
              Los datos se actualizan automáticamente con la información de la ABC.
            </p>
          )}
          {canEdit && !manualOverrideEnabled && (
            <p className="text-xs text-slate-500">
              Los datos se actualizan automáticamente con la información de la ABC. Activa el cambio manual para corregir estados que la ABC no reporta.
            </p>
          )}
          {canEdit && manualOverrideEnabled && (
            <p className="text-xs text-slate-500">
              Los cambios manuales tienen prioridad sobre los datos de la ABC. Los tramos modificados se muestran con borde amarillo.
              {hasOverrideChanges && <span className="text-amber-400 ml-1">· Hay cambios pendientes por publicar.</span>}
            </p>
          )}
        </div>

        {/* Mensaje General */}
        <div className="bg-slate-800/50 border border-slate-700 rounded-xl p-4 space-y-3">
          <label className="flex items-center gap-2 text-sm font-semibold text-slate-200">
            <Globe className="w-4 h-4 text-emerald-400" />
            Mensaje General para toda la carretera
            {manualOverrideEnabled && <span className="text-amber-400 text-xs">(estado manual)</span>}
          </label>
          <input
            type="text"
            value={mensajeGeneral}
            onChange={(e) => setMensajeGeneral(e.target.value)}
            disabled={!canEdit}
            placeholder="Ej: Carretera transitable con precaución por lluvias"
            className="w-full px-4 py-2.5 bg-slate-900 border border-slate-700 rounded-lg text-sm text-slate-200 
              placeholder:text-slate-500 focus:outline-none focus:border-emerald-500 focus:ring-1 focus:ring-emerald-500/20
              disabled:opacity-60 disabled:cursor-not-allowed"
          />
        </div>

        {/* Tramos */}
        <div className="space-y-3">
          {tramos.map((tramo) => {
            const config = TRAMOS_CONFIG[tramo.zona];
            if (!config) return null;

            const estadoActual = ESTADOS.find(e => e.valor === tramo.nivelAlerta) || ESTADOS[0];
            const esCritico = tramo.nivelAlerta >= 2;
            const fueModificado = tramosModificados.has(tramo.zona);
            const esManual = tramo.fuente === 'manual';

            return (
              <div
                key={tramo.zona}
                className={`bg-slate-800/50 border rounded-xl p-4 transition-all ${
                  esCritico 
                    ? `${estadoActual.bg} ${estadoActual.border}` 
                    : fueModificado 
                      ? 'border-amber-500/50' 
                      : 'border-slate-700'
                }`}
              >
                <div className="flex items-center justify-between mb-3">
                  <div className="flex items-center gap-3">
                    <span className="text-xl">{config.emoji}</span>
                    <div>
                      <h3 className="text-sm font-bold text-slate-100 flex items-center gap-2">
                        {config.label}
                        {fueModificado && (
                          <span className="text-[10px] px-1.5 py-0.5 bg-amber-500/20 text-amber-400 rounded font-normal">
                            modificado
                          </span>
                        )}
                        {esManual && (
                          <span className="text-[10px] px-1.5 py-0.5 bg-amber-500/10 text-amber-300 rounded font-normal">
                            🔒 manual
                          </span>
                        )}
                      </h3>
                      <p className="text-[10px] text-slate-500 font-mono">{config.km}</p>
                    </div>
                  </div>

                  <span className={`px-3 py-1 rounded-full text-xs font-bold ${estadoActual.bg} ${estadoActual.text} border ${estadoActual.border}`}>
                    {estadoActual.emoji} {estadoActual.label}
                    {esManual && ' (manual)'}
                  </span>
                </div>

                <div className="flex items-center gap-2 mb-3">
                  {ESTADOS.map(estado => {
                    const esActual = tramo.nivelAlerta === estado.valor;
                    const highlightThis = esManual || estado.valor !== 1;
                    return (
                      <button
                        key={estado.valor}
                        onClick={() => handleTramoChange(tramo.zona, estado.valor)}
                        disabled={!canEdit || !manualOverrideEnabled}
                        className={`flex-1 flex items-center justify-center gap-1.5 py-2 rounded-lg text-xs font-bold border-2 transition-all ${
                          esActual
                            ? `${estado.bg} ${estado.border} ${estado.text} shadow-lg`
                            : highlightThis
                              ? `border-slate-600 text-slate-400 hover:${estado.border} hover:${estado.text} disabled:opacity-60`
                              : `border-slate-700 text-slate-600 hover:border-slate-600 disabled:opacity-40 disabled:cursor-not-allowed`
                        } ${!canEdit || !manualOverrideEnabled ? 'cursor-not-allowed' : 'cursor-pointer'}`}
                      >
                        <span>{estado.emoji}</span>
                        <span className="hidden sm:inline">{estado.label}</span>
                      </button>
                    );
                  })}
                </div>

                <div className={`flex items-center gap-2 transition-all ${esCritico ? 'opacity-100' : 'opacity-60'}`}>
                  <MessageSquare className={`w-4 h-4 flex-shrink-0 ${esCritico ? 'text-yellow-400' : 'text-slate-600'}`} />
                  <input
                    type="text"
                    value={tramo.mensaje || ''}
                    onChange={(e) => handleMensajeChange(tramo.zona, e.target.value)}
                    disabled={!canEdit || !manualOverrideEnabled}
                    placeholder={esCritico ? 'Describe el problema (ej: Derrumbe en Km 86)' : 'Mensaje opcional...'}
                    className={`flex-1 px-3 py-2 bg-slate-900 border rounded-lg text-xs text-slate-200 placeholder:text-slate-600 
                      focus:outline-none focus:ring-1 disabled:opacity-50 disabled:cursor-not-allowed
                      ${esCritico 
                        ? 'border-yellow-500/30 focus:border-yellow-500 focus:ring-yellow-500/20' 
                        : 'border-slate-700 focus:border-emerald-500 focus:ring-emerald-500/20'
                    }`}
                  />
                </div>
              </div>
            );
          })}
        </div>

        {/* Footer actions */}
        <div className="flex items-center justify-between pt-4 border-t border-slate-700">
          <p className="text-xs text-slate-500">
            ⚡ Los cambios se publican inmediatamente en el mapa y se notifican a los usuarios
          </p>
          <button
            onClick={handleGuardar}
            disabled={updateTramos.isPending || !canEdit}
            className="flex items-center gap-2 px-6 py-3 bg-emerald-600 hover:bg-emerald-500 
              disabled:opacity-40 disabled:cursor-not-allowed text-white text-sm font-bold 
              rounded-xl transition-all shadow-lg shadow-emerald-500/20"
          >
            {updateTramos.isPending ? (
              <>
                <Loader2 className="w-4 h-4 animate-spin" />
                Publicando...
              </>
            ) : (
              <>
                <Save className="w-4 h-4" />
                Publicar Actualización
              </>
            )}
          </button>
        </div>

        {lastUpdate && (
          <p className="text-center text-[10px] text-slate-600">
            Última actualización: {lastUpdate} {describeUpdateSource(data?.actualizadoPor)}
          </p>
        )}
      </div>
    </Layout>
  );
}

