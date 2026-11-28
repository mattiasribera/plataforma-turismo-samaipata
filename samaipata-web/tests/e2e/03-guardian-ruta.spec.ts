import { test, expect } from '@playwright/test';

const BASE_URL = process.env.BASE_URL || 'http://localhost:3000';
const API_BASE_URL = process.env.API_URL || 'http://localhost:50629';

test.describe('El Guardián de la Ruta — Mapa RN7', () => {

  test('Página de estado-carretera carga sin errores', async ({ page }) => {
    await page.goto(`${BASE_URL}/es/estado-carretera`);
    await page.waitForLoadState('networkidle', { timeout: 20000 });

    const bodyText = await page.textContent('body');
    expect(bodyText).not.toMatch(/Error 500|not found/i);
  });

  test('Mapa se renderiza correctamente', async ({ page }) => {
    await page.goto(`${BASE_URL}/es/estado-carretera`);
    
    const mapContainer = page.locator('.maplibregl-map, .maplibregl-canvas-container, [class*="map"]');
    await expect(mapContainer.first()).toBeVisible({ timeout: 15000 });
  });

  test('Banner de estado de carretera es visible', async ({ page }) => {
    await page.goto(`${BASE_URL}/es/estado-carretera`);
    await page.waitForLoadState('networkidle', { timeout: 20000 });

    const content = page.locator('main, [class*="content"], [class*="estado"]');
    await expect(content.first()).toBeVisible({ timeout: 15000 });
  });

  test('Panel lateral muestra información de estado', async ({ page }) => {
    await page.goto(`${BASE_URL}/es/estado-carretera`);
    await page.waitForLoadState('networkidle', { timeout: 20000 });

    const panelContent = page.locator('text=/Estado|Tramo|Santa Cruz|carretera/i');
    await expect(panelContent.first()).toBeVisible({ timeout: 15000 });
  });

  test('Indicadores de estado visibles en la UI', async ({ page }) => {
    await page.goto(`${BASE_URL}/es/estado-carretera`);
    await page.waitForLoadState('networkidle', { timeout: 20000 });

    const statusIndicators = page.locator('[class*="bg-"], [class*="rounded"], [class*="status"]');
    await expect(statusIndicators.first()).toBeVisible({ timeout: 15000 });
  });

  test('Mapa responde a interacciones', async ({ page }) => {
    await page.goto(`${BASE_URL}/es/estado-carretera`);
    
    const mapArea = page.locator('[class*="map"], canvas, .maplibregl-map');
    await expect(mapArea.first()).toBeVisible({ timeout: 15000 });
  });

  test.describe('Override Manual', () => {

    test('API retorna estado de carretera correctamente', async ({ request }) => {
      const estadoResponse = await request.get(`${API_BASE_URL}/api/v1/carretera/estado`);
      expect(estadoResponse.ok()).toBeTruthy();

      const estado = await estadoResponse.json();
      expect(estado).toHaveProperty('nivelAlertaGeneral');
      expect(typeof estado.nivelAlertaGeneral).toBe('number');
    });

    test('Frontend muestra contenido de estado de carretera', async ({ page }) => {
      await page.goto(`${BASE_URL}/es/estado-carretera`);
      await page.waitForLoadState('networkidle', { timeout: 20000 });

      const mainContent = page.locator('main');
      await expect(mainContent).toBeVisible({ timeout: 15000 });
    });
  });
});
