/**
 * Cliente API para PlanViaje — Persistencia de itinerarios en servidor.
 *
 * PROTOCOLO:
 *   GET    /api/plan-viaje?token=    → Obtener plan (device-token)
 *   PUT    /api/plan-viaje           → Crear/actualizar plan (upsert)
 *   DELETE /api/plan-viaje?token=    → Eliminar plan (soft-delete)
 *
 * El device-token se gestiona en localStorage bajo la clave "samaipata-device-token".
 */

import apiClient from "@/lib/api-client";

// ── Constantes ──────────────────────────────────────────────────────────────

const DEVICE_TOKEN_KEY = "samaipata-device-token";

// ── Tipos públicos ──────────────────────────────────────────────────────────

/** Ítem que se envía al servidor (mapea a SavePlanViajeItemDto del backend). */
export interface PlanItem {
  atractivoId: string;
  orden: number;
  visitado: boolean;
  notas?: string | null;
}

/** DTO de respuesta para el plan de viaje completo (mapea a PlanViajeDto). */
export interface PlanViajeDto {
  id: string;
  deviceToken: string;
  email: string | null;
  createdAt: string;
  updatedAt: string | null;
  items: PlanViajeItemDto[];
}

/** DTO de respuesta para un ítem del plan (mapea a PlanViajeItemDto). */
export interface PlanViajeItemDto {
  id: string;
  planViajeId: string;
  atractivoId: string;
  orden: number;
  visitado: boolean;
  notas: string | null;
}

// ── Device Token ────────────────────────────────────────────────────────────

/** Genera un UUID v4 usando crypto.randomUUID() con fallback manual. */
function generateUUID(): string {
  if (typeof crypto !== "undefined" && typeof crypto.randomUUID === "function") {
    return crypto.randomUUID();
  }
  // Fallback para entornos sin crypto.randomUUID
  return "xxxxxxxx-xxxx-4xxx-yxxx-xxxxxxxxxxxx".replace(/[xy]/g, (c) => {
    const r = (Math.random() * 16) | 0;
    const v = c === "x" ? r : (r & 0x3) | 0x8;
    return v.toString(16);
  });
}

/**
 * Retorna el device-token desde localStorage.
 * Si no existe, genera un UUID v4, lo persiste y lo retorna.
 * Solo funciona en el cliente (browser).
 */
export function getDeviceToken(): string {
  if (typeof window === "undefined") {
    return "";
  }

  let token = localStorage.getItem(DEVICE_TOKEN_KEY);
  if (!token) {
    token = generateUUID();
    localStorage.setItem(DEVICE_TOKEN_KEY, token);
  }
  return token;
}

// ── Funciones API ───────────────────────────────────────────────────────────

/**
 * Obtiene el plan de viaje desde el servidor.
 * Retorna null si no existe plan para el device-token dado.
 */
export async function getPlan(
  deviceToken: string
): Promise<PlanViajeDto | null> {
  try {
    const response = await apiClient.get<PlanViajeDto>("/plan-viaje", {
      params: { token: deviceToken },
    });
    return response.data;
  } catch (error) {
    // 404 = plan no encontrado (comportamiento esperado)
    if (
      typeof error === "object" &&
      error !== null &&
      "response" in error &&
      (error as { response: { status: number } }).response?.status === 404
    ) {
      return null;
    }
    // Cualquier otro error se relanza
    throw error;
  }
}

/**
 * Crea o actualiza (upsert) un plan de viaje en el servidor.
 * Retorna el plan persistido con los datos completos.
 */
export async function savePlan(
  deviceToken: string,
  email: string | null,
  items: PlanItem[]
): Promise<PlanViajeDto> {
  const response = await apiClient.put<PlanViajeDto>("/plan-viaje", {
    deviceToken,
    email,
    items,
  });
  return response.data;
}

/**
 * Elimina (soft-delete) un plan de viaje del servidor.
 * Lanza error si la operación falla.
 */
export async function deletePlan(deviceToken: string): Promise<void> {
  await apiClient.delete("/plan-viaje", {
    params: { token: deviceToken },
  });
}

// ── Helpers de mapeo ────────────────────────────────────────────────────────

/**
 * Convierte el estado interno del itinerario (atractivos + orden) al
 * formato que espera la API (PlanItem[]).
 */
export function buildPlanItems(
  ids: string[],
  visitados: Map<string, boolean>,
  notas?: Map<string, string | null>
): PlanItem[] {
  return ids.map((id, index) => ({
    atractivoId: id,
    orden: index,
    visitado: visitados.get(id) ?? false,
    notas: notas?.get(id) ?? null,
  }));
}
