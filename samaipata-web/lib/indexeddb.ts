import { openDB, DBSchema, IDBPDatabase } from 'idb';
import { OfflineBundle } from '@/types';

/** ── Road Status Record ─────────────────────────────── */
export interface RoadStatusRecord {
  id?: string;
  nivelAlertaGeneral: number;
  mensajeGeneral: string | null;
  tramos: Array<{ zona: string; nivelAlerta: number; mensaje: string | null }>;
  fechaActualizacion: string;
  cachedAt: string;
}

/** ── Incidente Offline Record ───────────────────────── */
export interface IncidenteRecord {
  id: string;
  tipo: string;
  nivel: number;
  mensaje: string | null;
  sector: string | null;
  progInicio: number | null;
  eventos: string[] | null;
  latitud: number;
  longitud: number;
  fecha: string | null;
  isManual: boolean;
}

interface SamaipataDB extends DBSchema {
  offline_bundles: {
    key: string;
    value: OfflineBundle;
  };
  atractivos: {
    key: string;
    value: {
      id: string;
      slug: string;
      nombre: string;
      descripcion: string;
      descripcionLarga: string;
      imagenUrl: string;
      galeria: string[];
      latitud: number | null;
      longitud: number | null;
      categoria: { id?: number; nombre: string; slug?: string } | null;
      updatedAt: string;
    };
    indexes: { 'by-nombre': string; 'by-actualizacion': string };
  };
  servicios: {
    key: string;
    value: {
      id: string;
      slug: string;
      nombre: string;
      descripcion: string;
      imagenPrincipal: string;
      galeria: string[];
      latitud: number | null;
      longitud: number | null;
      categoria: { nombre: string } | null;
      updatedAt: string;
    };
    indexes: { 'by-nombre': string; 'by-actualizacion': string };
  };
  metadatos: {
    key: string;
    value: {
      clave: string;
      valor: string;
      actualizado: string;
    };
  };
  carretera_estado: {
    key: string;  // always 'latest'
    value: RoadStatusRecord;
  };
  incidentes: {
    key: string;
    value: IncidenteRecord;
    indexes: { 'by-tipo': string; 'by-nivel': number };
  };
}

const DB_NAME = 'SamaipataDB';
const DB_VERSION = 3;

let dbPromise: Promise<IDBPDatabase<SamaipataDB>> | null = null;

export function getDB() {
  if (!dbPromise) {
    dbPromise = openDB<SamaipataDB>(DB_NAME, DB_VERSION, {
      // eslint-disable-next-line @typescript-eslint/no-unused-vars
      upgrade(db, _oldVersion) {
        if (!db.objectStoreNames.contains('offline_bundles')) {
          db.createObjectStore('offline_bundles', { keyPath: 'zona' });
        }
        if (!db.objectStoreNames.contains('atractivos')) {
          const atStore = db.createObjectStore('atractivos', { keyPath: 'id' });
          atStore.createIndex('by-nombre', 'nombre');
          atStore.createIndex('by-actualizacion', 'updatedAt');
        }
        if (!db.objectStoreNames.contains('servicios')) {
          const svStore = db.createObjectStore('servicios', { keyPath: 'id' });
          svStore.createIndex('by-nombre', 'nombre');
          svStore.createIndex('by-actualizacion', 'updatedAt');
        }
        if (!db.objectStoreNames.contains('metadatos')) {
          db.createObjectStore('metadatos', { keyPath: 'clave' });
        }
        // ── v3: Road status + incidentes ──────────────
        if (!db.objectStoreNames.contains('carretera_estado')) {
          db.createObjectStore('carretera_estado', { keyPath: 'id' });
        }
        if (!db.objectStoreNames.contains('incidentes')) {
          const incStore = db.createObjectStore('incidentes', { keyPath: 'id' });
          incStore.createIndex('by-tipo', 'tipo');
          incStore.createIndex('by-nivel', 'nivel');
        }
      },
    });
  }
  return dbPromise;
}

export const db = {
  async saveAtractivos(items: SamaipataDB['atractivos']['value'][]) {
    const database = await getDB();
    const tx = database.transaction('atractivos', 'readwrite');
    await Promise.all([
      ...items.map((item) => tx.store.put(item)),
      tx.done,
    ]);
    await database.put('metadatos', {
      clave: 'atractivos_sync',
      valor: items.length.toString(),
      actualizado: new Date().toISOString(),
    });
  },

  async getAtractivos(): Promise<SamaipataDB['atractivos']['value'][]> {
    const database = await getDB();
    return database.getAll('atractivos');
  },

  async getAtractivoById(id: string): Promise<SamaipataDB['atractivos']['value'] | undefined> {
    const database = await getDB();
    return database.get('atractivos', id);
  },

  async getAtractivoBySlug(slug: string): Promise<SamaipataDB['atractivos']['value'] | undefined> {
    const database = await getDB();
    const all = await database.getAllFromIndex('atractivos', 'by-nombre');
    return all.find((a) => a.slug.toLowerCase() === slug.toLowerCase());
  },

  async saveServicios(items: SamaipataDB['servicios']['value'][]) {
    const database = await getDB();
    const tx = database.transaction('servicios', 'readwrite');
    await Promise.all([
      ...items.map((item) => tx.store.put(item)),
      tx.done,
    ]);
    await database.put('metadatos', {
      clave: 'servicios_sync',
      valor: items.length.toString(),
      actualizado: new Date().toISOString(),
    });
  },

  async getServicios(): Promise<SamaipataDB['servicios']['value'][]> {
    const database = await getDB();
    return database.getAll('servicios');
  },

  async getServicioById(id: string): Promise<SamaipataDB['servicios']['value'] | undefined> {
    const database = await getDB();
    return database.get('servicios', id);
  },

  async getServicioBySlug(slug: string): Promise<SamaipataDB['servicios']['value'] | undefined> {
    const database = await getDB();
    const all = await database.getAllFromIndex('servicios', 'by-nombre');
    return all.find((s) => s.slug.toLowerCase() === slug.toLowerCase());
  },

  async getLastSync(clave: string): Promise<string | null> {
    const database = await getDB();
    const meta = await database.get('metadatos', clave);
    return meta?.actualizado ?? null;
  },

  // ── Offline Bundles ──────────────────────────────────
  async saveBundle(bundle: OfflineBundle) {
    const database = await getDB();
    await database.put('offline_bundles', bundle);
    await database.put('metadatos', {
      clave: `bundle_${bundle.zona}`,
      valor: bundle.generadoEn,
      actualizado: new Date().toISOString(),
    });
  },

  async getBundle(zona: string): Promise<OfflineBundle | undefined> {
    const database = await getDB();
    return database.get('offline_bundles', zona);
  },

  async deleteBundle(zona: string) {
    const database = await getDB();
    await database.delete('offline_bundles', zona);
    await database.delete('metadatos', `bundle_${zona}`);
  },

  // ── Road Status (offline) ────────────────────────────
  async saveRoadStatus(status: RoadStatusRecord) {
    const database = await getDB();
    await database.put('carretera_estado', { ...status, id: 'latest' });
    await database.put('metadatos', {
      clave: 'carretera_status_sync',
      valor: String(status.nivelAlertaGeneral),
      actualizado: new Date().toISOString(),
    });
  },

  async getRoadStatus(): Promise<RoadStatusRecord | undefined> {
    const database = await getDB();
    return database.get('carretera_estado', 'latest');
  },

  async clearRoadStatus() {
    const database = await getDB();
    await database.delete('carretera_estado', 'latest');
    await database.delete('metadatos', 'carretera_status_sync');
  },

  // ── Incidentes (offline) ─────────────────────────────
  async saveIncidentes(items: IncidenteRecord[]) {
    const database = await getDB();
    const tx = database.transaction('incidentes', 'readwrite');
    await Promise.all([
      ...items.map((item) => tx.store.put(item)),
      tx.done,
    ]);
    await database.put('metadatos', {
      clave: 'incidentes_sync',
      valor: items.length.toString(),
      actualizado: new Date().toISOString(),
    });
  },

  async getIncidentes(): Promise<IncidenteRecord[]> {
    const database = await getDB();
    return database.getAll('incidentes');
  },

  async getIncidentesByNivel(minNivel: number): Promise<IncidenteRecord[]> {
    const database = await getDB();
    const all = await database.getAll('incidentes');
    return all.filter(i => i.nivel >= minNivel);
  },

  async clearIncidentes() {
    const database = await getDB();
    const tx = database.transaction('incidentes', 'readwrite');
    await tx.store.clear();
    await tx.done;
    await database.delete('metadatos', 'incidentes_sync');
  },
};
