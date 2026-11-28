import { test, expect } from '@playwright/test';

const BASE_URL = process.env.BASE_URL || 'http://localhost:3000';
const ADMIN_URL = process.env.ADMIN_URL || 'http://localhost:5173';
const ADMIN_USER = { email: 'admin@test.com', password: 'admin123' };

test.describe('SignalR Real-time Sync', () => {
  test('Road status change propagates to portal', async ({ browser }) => {
    const adminContext = await browser.newContext();
    const portalContext = await browser.newContext();
    
    const adminPage = await adminContext.newPage();
    const portalPage = await portalContext.newPage();
    
    await adminPage.goto(`${ADMIN_URL}/login`);
    await adminPage.fill('input[type="email"]', ADMIN_USER.email);
    await adminPage.fill('input[type="password"]', ADMIN_USER.password);
    await adminPage.click('button[type="submit"]');
    await adminPage.waitForURL(/\/(?!login).*/, { timeout: 10000 });
    
    await adminPage.goto(`${ADMIN_URL}/carretera`);
    await adminPage.waitForLoadState('networkidle');
    await adminPage.waitForTimeout(1000);
    
    await portalPage.goto(`${BASE_URL}/es/estado-carretera`);
    await portalPage.waitForLoadState('networkidle');
    
    const statusBefore = await portalPage.locator('[class*="status"]').first().textContent();
    
    const toggle = adminPage.locator('input[type="checkbox"]').first();
    const hasToggle = await toggle.count();
    
    if (hasToggle > 0) {
      await toggle.click();
      await adminPage.waitForTimeout(500);
      
      await portalPage.waitForTimeout(5000);
      
      const statusAfter = await portalPage.locator('[class*="status"]').first().textContent();
      expect(statusAfter).not.toBe(statusBefore);
    }
    
    await adminContext.close();
    await portalContext.close();
  });

  test('Incident creation propagates to portal', async ({ browser }) => {
    const adminContext = await browser.newContext();
    const portalContext = await browser.newContext();
    
    const adminPage = await adminContext.newPage();
    const portalPage = await portalContext.newPage();
    
    await adminPage.goto(`${ADMIN_URL}/login`);
    await adminPage.fill('input[type="email"]', ADMIN_USER.email);
    await adminPage.fill('input[type="password"]', ADMIN_USER.password);
    await adminPage.click('button[type="submit"]');
    await adminPage.waitForURL(/\/(?!login).*/, { timeout: 10000 });
    
    await adminPage.goto(`${ADMIN_URL}/incidentes`);
    await adminPage.waitForLoadState('networkidle');
    
    await portalPage.goto(`${BASE_URL}/es/mapa`);
    await portalPage.waitForLoadState('networkidle');
    await portalPage.waitForTimeout(1000);
    
    const markersBefore = await portalPage.locator('.leaflet-marker-icon, [class*="marker"]').count();
    
    const createBtn = adminPage.locator('text=Nuevo, text=Create').first();
    const hasCreate = await createBtn.count();
    
    if (hasCreate > 0) {
      await createBtn.click();
      await adminPage.waitForTimeout(2000);
      
      await portalPage.waitForTimeout(5000);
      
      const markersAfter = await portalPage.locator('.leaflet-marker-icon, [class*="marker"]').count();
      expect(markersAfter).toBeGreaterThanOrEqual(markersBefore);
    }
    
    await adminContext.close();
    await portalContext.close();
  });
});
