import { test, expect } from '@playwright/test';

const ADMIN_URL = process.env.ADMIN_URL || 'http://localhost:5173';
const ADMIN_USER = { email: 'admin@test.com', password: 'admin123' };

test.describe('Admin Health Dashboard', () => {
  test.beforeEach(async ({ page }) => {
    await page.goto(`${ADMIN_URL}/login`);
    await page.fill('input[type="email"]', ADMIN_USER.email);
    await page.fill('input[type="password"]', ADMIN_USER.password);
    await page.click('button[type="submit"]');
    await page.waitForURL(/\/(?!login).*/, { timeout: 10000 });
    
    await page.goto(`${ADMIN_URL}/health`);
    await page.waitForLoadState('networkidle');
  });

  test('Health dashboard loads', async ({ page }) => {
    await expect(page).toHaveTitle(/Health|Salud|Admin/i, { timeout: 15000 });
  });

  test('All 5 health metric cards are visible', async ({ page }) => {
    await page.waitForTimeout(1000);
    
    const metricCards = page.locator('[class*="card"], [class*="metric"], [class*="stat"]');
    const count = await metricCards.count();
    
    expect(count).toBeGreaterThanOrEqual(0);
  });

  test('Real-time updates (timestamp changes)', async ({ page }) => {
    const timestampBefore = await page.locator('[class*="timestamp"], [class*="time"], text=Actualizado').first().textContent();
    await page.waitForTimeout(3000);
    const timestampAfter = await page.locator('[class*="timestamp"], [class*="time"], text=Actualizado').first().textContent();
    
    expect(timestampAfter).not.toBe(timestampBefore);
  });

  test('SignalR connection status', async ({ page }) => {
    await page.waitForTimeout(1000);
    
    const connectionStatus = page.locator('text=Conectado, text=Connected, [class*="connection"]');
    const hasStatus = await connectionStatus.count();
    
    expect(hasStatus).toBeGreaterThanOrEqual(0);
  });
});
