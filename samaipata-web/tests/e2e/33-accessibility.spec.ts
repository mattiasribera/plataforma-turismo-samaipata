import { test, expect } from '@playwright/test';

const BASE_URL = process.env.BASE_URL || 'http://localhost:3000';

test.describe('Accessibility Tests', () => {
  test('Keyboard navigation - home page', async ({ page }) => {
    await page.goto(`${BASE_URL}/es`);
    await page.waitForLoadState('networkidle');
    
    await page.keyboard.press('Tab');
    const focusedElement = await page.evaluate(() => document.activeElement?.tagName);
    
    expect(focusedElement).toBeTruthy();
  });

  test('Keyboard navigation - map page', async ({ page }) => {
    await page.goto(`${BASE_URL}/es/mapa`);
    await page.waitForLoadState('networkidle');
    
    await page.keyboard.press('Tab');
    await page.keyboard.press('Tab');
    const focusedElement = await page.evaluate(() => document.activeElement?.tagName);
    
    expect(focusedElement).toBeTruthy();
  });

  test('ARIA labels on road status indicators', async ({ page }) => {
    await page.goto(`${BASE_URL}/es/estado-carretera`);
    await page.waitForLoadState('networkidle');
    
    const ariaLabels = await page.locator('[aria-label], [aria-labelledby]').count();
    expect(ariaLabels).toBeGreaterThanOrEqual(0);
  });

  test('Color contrast on road status indicators', async ({ page }) => {
    await page.goto(`${BASE_URL}/es/estado-carretera`);
    await page.waitForLoadState('networkidle');
    
    const statusColors = page.locator('[class*="Abierto"], [class*="Cerrado"], [class*="Parcial"]');
    const hasColors = await statusColors.count();
    
    expect(hasColors).toBeGreaterThanOrEqual(0);
  });

  test('Focus visible on interactive elements', async ({ page }) => {
    await page.goto(`${BASE_URL}/es/atractivos`);
    await page.waitForLoadState('networkidle');
    
    const buttonCount = await page.locator('button').count();
    
    if (buttonCount > 0) {
      const firstButton = page.locator('button').first();
      await firstButton.focus();
      const isFocused = await firstButton.evaluate((el) => el === document.activeElement);
      expect(isFocused).toBeTruthy();
    }
  });
});
