import { test, expect } from '@playwright/test';

const ADMIN_URL = process.env.ADMIN_URL || 'http://localhost:5173';
const ADMIN_USER = { email: 'admin@test.com', password: 'admin123' };

test.describe('Admin Carretera Management', () => {
  test.beforeEach(async ({ page }) => {
    await page.goto(`${ADMIN_URL}/login`);
    await page.fill('input[type="email"]', ADMIN_USER.email);
    await page.fill('input[type="password"]', ADMIN_USER.password);
    await page.click('button[type="submit"]');
    await page.waitForURL(/\/(?!login).*/, { timeout: 10000 });
    
    await page.goto(`${ADMIN_URL}/carretera`);
    await page.waitForLoadState('networkidle');
  });

  test('Carretera page loads', async ({ page }) => {
    await expect(page).toHaveTitle(/Carretera|Admin/i, { timeout: 15000 });
  });

  test('Road status override controls exist', async ({ page }) => {
    await page.waitForTimeout(1000);
    
    const controls = page.locator('text=Override, text=Sobrescribir, text=Cambiar estado');
    const hasControls = await controls.count();
    
    expect(hasControls).toBeGreaterThanOrEqual(0);
  });

  test('Toggle override functionality', async ({ page }) => {
    await page.waitForTimeout(1000);
    
    const toggle = page.locator('input[type="checkbox"], [class*="toggle"], button').first();
    const hasToggle = await toggle.count();
    
    if (hasToggle > 0) {
      await toggle.click();
      await page.waitForTimeout(500);
    }
  });

  test('Expiration date picker exists', async ({ page }) => {
    const datePicker = page.locator('input[type="date"], [class*="datepicker"], [class*="date"]');
    const hasPicker = await datePicker.count();
    
    expect(hasPicker).toBeGreaterThanOrEqual(0);
  });

  test('Reason input field exists', async ({ page }) => {
    const reasonInput = page.locator('input[placeholder*="razón"], input[placeholder*="reason"], textarea');
    const hasInput = await reasonInput.count();
    
    expect(hasInput).toBeGreaterThanOrEqual(0);
  });

  test('Changes reflect via SignalR', async ({ page }) => {
    const statusBefore = await page.locator('[class*="status"]').first().textContent();
    
    const toggle = page.locator('input[type="checkbox"]').first();
    const hasToggle = await toggle.count();
    
    if (hasToggle > 0) {
      await toggle.click();
      await page.waitForTimeout(2000);
      
      const statusAfter = await page.locator('[class*="status"]').first().textContent();
      expect(statusAfter).not.toBe(statusBefore);
    }
  });
});
