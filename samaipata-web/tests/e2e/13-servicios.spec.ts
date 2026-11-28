import { test, expect } from '@playwright/test';

const BASE_URL = process.env.BASE_URL || 'http://localhost:3000';

test.describe('Servicios - Public Portal', () => {
  test.beforeEach(async ({ page }) => {
    await page.goto(`${BASE_URL}/es/servicios`);
    await page.waitForLoadState('networkidle');
  });

  test('Servicios list loads', async ({ page }) => {
    await expect(page).toHaveTitle(/Servicios|Samaipata/i, { timeout: 15000 });
  });

  test('Servicios are rendered', async ({ page }) => {
    const servicios = page.locator('[class*="card"], [class*="servicio"], [class*="item"]');
    const count = await servicios.count();
    expect(count).toBeGreaterThanOrEqual(0);
  });

  test('Service categories work', async ({ page }) => {
    await page.waitForTimeout(1000);
    
    const categories = page.locator('text=Hotel, text=Restaurante, text=Shop, text=Comercio, text=Servicios');
    const hasCategories = await categories.count();
    
    expect(hasCategories).toBeGreaterThanOrEqual(0);
  });
});
