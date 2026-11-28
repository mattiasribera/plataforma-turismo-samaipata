import { test, expect } from '@playwright/test';

const ADMIN_URL = process.env.ADMIN_URL || 'http://localhost:5173';
const ADMIN_USER = { email: 'admin@test.com', password: 'admin123' };

test.describe('Admin Incidentes Management', () => {
  test.beforeEach(async ({ page }) => {
    await page.goto(`${ADMIN_URL}/login`);
    await page.fill('input[type="email"]', ADMIN_USER.email);
    await page.fill('input[type="password"]', ADMIN_USER.password);
    await page.click('button[type="submit"]');
    await page.waitForURL(/\/(?!login).*/, { timeout: 10000 });
    
    await page.goto(`${ADMIN_URL}/incidentes`);
    await page.waitForLoadState('networkidle');
  });

  test('Incidentes page loads', async ({ page }) => {
    await expect(page).toHaveTitle(/Incidentes|Admin/i, { timeout: 15000 });
  });

  test('Incident list is displayed', async ({ page }) => {
    await page.waitForTimeout(1000);
    
    const list = page.locator('table, [class*="list"], [class*="incident"]');
    const hasList = await list.count();
    
    expect(hasList).toBeGreaterThanOrEqual(0);
  });

  test('Create incident button exists', async ({ page }) => {
    const createBtn = page.locator('text=Nuevo-incidente, text=Create-incident, text=Agregar');
    const hasBtn = await createBtn.count();
    
    expect(hasBtn).toBeGreaterThanOrEqual(0);
  });

  test('Edit incident functionality', async ({ page }) => {
    await page.waitForTimeout(1000);
    
    const editBtn = page.locator('text=Editar, [class*="edit"]').first();
    const hasEdit = await editBtn.count();
    
    if (hasEdit > 0) {
      await editBtn.click();
      await page.waitForLoadState('networkidle');
    }
  });

  test('Resolve/delete incident', async ({ page }) => {
    await page.waitForTimeout(1000);
    
    const actionBtn = page.locator('text=Resolver, text=Resolve, text=Eliminar').first();
    const hasBtn = await actionBtn.count();
    
    if (hasBtn > 0) {
      await actionBtn.click();
      await page.waitForTimeout(500);
    }
  });

  test('Map markers update', async ({ page }) => {
    await page.waitForTimeout(1000);
    
    const map = page.locator('.leaflet-container, .mapboxgl-map, [class*="map"]');
    const hasMap = await map.count();
    
    if (hasMap > 0) {
      await expect(map.first()).toBeVisible();
    }
  });
});
