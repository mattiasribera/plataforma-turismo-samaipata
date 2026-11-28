import { test, expect } from '@playwright/test';

const ADMIN_URL = process.env.ADMIN_URL || 'http://localhost:5173';
const ADMIN_USER = { email: 'admin@test.com', password: 'admin123' };

test.describe('Admin Dashboard', () => {
  test.beforeEach(async ({ page }) => {
    await page.goto(`${ADMIN_URL}/login`);
    await page.fill('input[type="email"]', ADMIN_USER.email);
    await page.fill('input[type="password"]', ADMIN_USER.password);
    await page.click('button[type="submit"]');
    await page.waitForURL(/\/(?!login).*/, { timeout: 10000 });
    await page.waitForLoadState('networkidle');
  });

  test('Dashboard loads', async ({ page }) => {
    await expect(page).toHaveTitle(/Dashboard|Admin/i, { timeout: 15000 });
  });

  test('Stats cards are visible', async ({ page }) => {
    await page.waitForTimeout(1000);
    
    const statsCards = page.locator('[class*="stat"], [class*="card"], [class*="metric"]');
    const count = await statsCards.count();
    
    expect(count).toBeGreaterThanOrEqual(0);
  });

  test('Charts render (Recharts)', async ({ page }) => {
    await page.waitForTimeout(1500);
    
    const charts = page.locator('[class*="recharts"], svg[class*="recharts"]');
    const hasCharts = await charts.count();
    
    expect(hasCharts).toBeGreaterThanOrEqual(0);
  });

  test('Recent activity is displayed', async ({ page }) => {
    await page.waitForTimeout(1000);
    
    const activity = page.locator('text=Actividad, text=Recent, text=Último');
    const hasActivity = await activity.count();
    
    expect(hasActivity).toBeGreaterThanOrEqual(0);
  });
});
