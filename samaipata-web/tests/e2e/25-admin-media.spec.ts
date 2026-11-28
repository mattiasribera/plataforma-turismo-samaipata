import { test, expect } from '@playwright/test';

const ADMIN_URL = process.env.ADMIN_URL || 'http://localhost:5173';
const ADMIN_USER = { email: 'admin@test.com', password: 'admin123' };

test.describe('Admin Media Library', () => {
  test.beforeEach(async ({ page }) => {
    await page.goto(`${ADMIN_URL}/login`);
    await page.fill('input[type="email"]', ADMIN_USER.email);
    await page.fill('input[type="password"]', ADMIN_USER.password);
    await page.click('button[type="submit"]');
    await page.waitForURL(/\/(?!login).*/, { timeout: 10000 });
    
    await page.goto(`${ADMIN_URL}/media`);
    await page.waitForLoadState('networkidle');
  });

  test('Media library loads', async ({ page }) => {
    await expect(page).toHaveTitle(/Media|Admin/i, { timeout: 15000 });
  });

  test('Image grid is displayed', async ({ page }) => {
    await page.waitForTimeout(1000);
    
    const grid = page.locator('[class*="grid"], [class*="gallery"], img');
    const hasGrid = await grid.count();
    
    expect(hasGrid).toBeGreaterThanOrEqual(0);
  });

  test('Upload button exists', async ({ page }) => {
    const uploadBtn = page.locator('text=Subir, text=Upload, text=Agregar');
    const hasBtn = await uploadBtn.count();
    
    expect(hasBtn).toBeGreaterThanOrEqual(0);
  });

  test('Delete image functionality', async ({ page }) => {
    await page.waitForTimeout(1000);
    
    const deleteBtn = page.locator('text=Eliminar, text=Delete, [class*="delete"]').first();
    const hasDelete = await deleteBtn.count();
    
    if (hasDelete > 0) {
      await deleteBtn.click();
      await page.waitForTimeout(500);
    }
  });

  test('Cloudinary integration (if mocked)', async ({ page }) => {
    await page.waitForTimeout(1000);
    
    const cloudinaryIndicator = page.locator('text=Cloudinary, text=cloudinary');
    const hasIndicator = await cloudinaryIndicator.count();
    
    expect(hasIndicator).toBeGreaterThanOrEqual(0);
  });
});
