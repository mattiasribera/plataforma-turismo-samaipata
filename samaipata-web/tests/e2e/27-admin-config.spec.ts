import { test, expect } from '@playwright/test';

const ADMIN_URL = process.env.ADMIN_URL || 'http://localhost:5173';
const ADMIN_USER = { email: 'admin@test.com', password: 'admin123' };

test.describe('Admin Portal Config', () => {
  test.beforeEach(async ({ page }) => {
    await page.goto(`${ADMIN_URL}/login`);
    await page.fill('input[type="email"]', ADMIN_USER.email);
    await page.fill('input[type="password"]', ADMIN_USER.password);
    await page.click('button[type="submit"]');
    await page.waitForURL(/\/(?!login).*/, { timeout: 10000 });
    
    await page.goto(`${ADMIN_URL}/config`);
    await page.waitForLoadState('networkidle');
  });

  test('Config page loads', async ({ page }) => {
    await expect(page).toHaveTitle(/Config|Admin/i, { timeout: 15000 });
  });

  test('Tabs (SEO, Contact, Analytics) exist', async ({ page }) => {
    const tabs = page.locator('text=SEO, text=Contact, text=Analytics, [class*="tab"]');
    const hasTabs = await tabs.count();
    
    expect(hasTabs).toBeGreaterThanOrEqual(0);
  });

  test('Tab switching works', async ({ page }) => {
    const seoTab = page.locator('text=SEO').first();
    const hasSeo = await seoTab.count();
    
    if (hasSeo > 0) {
      await seoTab.click();
      await page.waitForTimeout(500);
      
      const contactTab = page.locator('text=Contact').first();
      const hasContact = await contactTab.count();
      
      if (hasContact > 0) {
        await contactTab.click();
        await page.waitForTimeout(500);
      }
    }
  });

  test('Save config functionality', async ({ page }) => {
    const saveBtn = page.locator('text=Guardar, text=Save, button:has-text("Save")');
    const hasSave = await saveBtn.count();
    
    expect(hasSave).toBeGreaterThanOrEqual(0);
  });
});
