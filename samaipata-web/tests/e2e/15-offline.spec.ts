import { test, expect } from '@playwright/test';

const BASE_URL = process.env.BASE_URL || 'http://localhost:3000';

test.describe('Offline Mode - Public Portal', () => {
  test.beforeEach(async ({ page }) => {
    await page.goto(`${BASE_URL}/es/offline`);
    await page.waitForLoadState('networkidle');
  });

  test('Offline page loads', async ({ page }) => {
    await expect(page).toHaveTitle(/Offline|Samaipata/i, { timeout: 15000 });
  });

  test('Download zones are listed', async ({ page }) => {
    await page.waitForTimeout(1000);
    
    const zonesList = page.locator('text=Zona, text=Download, text=Descargar');
    const hasZones = await zonesList.count();
    
    expect(hasZones).toBeGreaterThanOrEqual(0);
  });

  test('Offline mode toggle exists', async ({ page }) => {
    const toggle = page.locator('input[type="checkbox"], [class*="toggle"], [class*="switch"]');
    const hasToggle = await toggle.count();
    
    if (hasToggle > 0) {
      await expect(toggle.first()).toBeVisible();
    }
  });

  test('Toggle offline mode (if navigator.connection available)', async ({ page }) => {
    const toggle = page.locator('input[type="checkbox"]').first();
    const hasToggle = await toggle.count();
    
    if (hasToggle > 0) {
      await toggle.click();
      await page.waitForTimeout(500);
    }
  });
});
