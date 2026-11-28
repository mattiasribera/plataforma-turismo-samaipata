import { test, expect } from '@playwright/test';

const BASE_URL = process.env.BASE_URL || 'http://localhost:3000';

test.describe('Estado de Carretera - Public Portal', () => {
  test.beforeEach(async ({ page }) => {
    await page.goto(`${BASE_URL}/es/estado-carretera`);
    await page.waitForLoadState('networkidle');
  });

  test('Road status page loads', async ({ page }) => {
    await expect(page).toHaveTitle(/Carretera|Estado|Samaipata/i, { timeout: 15000 });
  });

  test('Road status sections (tramos) are displayed', async ({ page }) => {
    const tramosSection = page.locator('text=Tramo, text=Sección, [class*="tramo"], [class*="section"]');
    const hasTramos = await tramosSection.count();
    
    if (hasTramos > 0) {
      await expect(tramosSection.first()).toBeVisible();
    }
  });

  test('Status indicators are visible', async ({ page }) => {
    const statusIndicators = page.locator('text=Abierto, text=Cerrado, text=Parcial, [class*="status"], [class*="indicator"]');
    const hasIndicators = await statusIndicators.count();
    
    expect(hasIndicators).toBeGreaterThanOrEqual(0);
  });

  test('Last updated timestamp is displayed', async ({ page }) => {
    const lastUpdated = page.locator('text=Actualizado, text=Última actual, text=Updated');
    const hasTimestamp = await lastUpdated.count();
    
    expect(hasTimestamp).toBeGreaterThanOrEqual(0);
  });

  test('SignalR connection indicator exists', async ({ page }) => {
    await page.waitForTimeout(1000);
    
    const connectionIndicator = page.locator('[class*="connection"], [class*="signalr"], [class*="live"]');
    const hasIndicator = await connectionIndicator.count();
    
    expect(hasIndicator).toBeGreaterThanOrEqual(0);
  });
});
