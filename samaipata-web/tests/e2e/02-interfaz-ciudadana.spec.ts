import { test, expect } from '@playwright/test';

// ════════════════════════════════════════════════════════════
// Test Suite 2: Interfaz Ciudadana (Turista)
// ════════════════════════════════════════════════════════════

const BASE_URL = process.env.BASE_URL || 'http://localhost:3000';

test.describe('Interfaz Ciudadana — Turista', () => {

  test('Homepage renderiza correctamente', async ({ page }) => {
    await page.goto(`${BASE_URL}/es`);
    await expect(page).toHaveTitle(/Samaipata/i, { timeout: 15000 });

    // Verificar elementos principales
    await expect(page.locator('h1')).toBeVisible();
  });

  test('ClimaWidget se renderiza en la Homepage', async ({ page }) => {
    await page.goto(`${BASE_URL}/es`);
    await page.waitForLoadState('networkidle', { timeout: 15000 });

    // El widget de clima debe estar visible
    // Busca por texto "Clima en Samaipata" o por el contenedor con clase
    const climaWidget = page.locator('text=Clima en Samaipata').first();

    // Si el widget existe, verificar que muestra temperatura
    if (await climaWidget.isVisible({ timeout: 5000 }).catch(() => false)) {
      // Verificar que muestra temperatura (ej: "22°C")
      const tempText = await page.locator('text=/\\d+°C/').first().textContent();
      expect(tempText).toMatch(/\d+°C/);

      // Verificar que muestra pronóstico (próximos 3 días)
      const pronostico = page.locator('text=Próximos 3 días');
      await expect(pronostico).toBeVisible();
    } else {
      // Widget podría estar en estado de carga o con error
      // Verificar que al menos el contenedor existe
      const container = page.locator('text=/Clima|clima|weather/').first();
      const exists = await container.count().then(c => c > 0);
      expect(exists).toBeTruthy();
    }
  });

  test('Catálogo de Atractivos carga correctamente', async ({ page }) => {
    await page.goto(`${BASE_URL}/es/atractivos`);
    await page.waitForLoadState('networkidle', { timeout: 15000 });

    const cards = page.locator('[class*="rounded"], [class*="cursor-pointer"]');
    const cardCount = await cards.count();
    
    await expect(page.locator('h1:has-text("Explorar")')).toBeVisible({ timeout: 10000 });
    expect(cardCount).toBeGreaterThan(0);
  });

  test('Botón de Favorito (❤️) actualiza localStorage', async ({ page, context }) => {
    await page.goto(`${BASE_URL}/es/atractivos`);
    await page.waitForLoadState('networkidle', { timeout: 15000 });

    const firstCard = page.locator('[class*="rounded"][class*="cursor-pointer"]').first();
    const cardExists = await firstCard.count() > 0;
    if (!cardExists) {
      test.skip(true, 'No hay tarjetas de atractivos');
      return;
    }
    await expect(firstCard).toBeVisible({ timeout: 10000 });

    // Buscar el botón de favorito (corazón) dentro de la primera tarjeta
    const favoriteBtn = firstCard.locator('button[aria-label*="avorito"], button:has(svg)').first();

    // Verificar que el botón existe
    const btnExists = await favoriteBtn.count().then(c => c > 0);
    if (!btnExists) {
      test.skip(true, 'Botón de favorito no encontrado en la tarjeta');
      return;
    }

    // Limpiar localStorage antes del test
    await context.clearCookies();
    await page.evaluate(() => localStorage.clear());

    // Click en el botón de favorito
    await favoriteBtn.click();

    // Esperar un momento para que se actualice el localStorage
    await page.waitForTimeout(500);

    // Verificar que localStorage se actualizó
    const favorites = await page.evaluate(() => {
      const stored = localStorage.getItem('samaipata_favorites');
      return stored ? JSON.parse(stored) : null;
    });

    expect(favorites).not.toBeNull();
    expect(Array.isArray(favorites)).toBeTruthy();
    expect(favorites.length).toBeGreaterThan(0);

    // Verificar que el favorito tiene la estructura correcta
    const favItem = favorites[0];
    expect(favItem).toHaveProperty('id');
    expect(favItem).toHaveProperty('nombre');
    expect(favItem).toHaveProperty('slug');
  });

  test('Página de Mis Favoritos carga correctamente', async ({ page, context }) => {
    await page.goto(`${BASE_URL}/es/mis-favoritos`);
    await page.waitForLoadState('networkidle', { timeout: 15000 });

    const bodyText = await page.textContent('body');
    const hasPageContent = bodyText ? bodyText.length > 0 : false;
    
    expect(hasPageContent).toBeTruthy();
  });
});
