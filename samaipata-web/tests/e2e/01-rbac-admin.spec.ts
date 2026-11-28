import { test, expect, chromium } from '@playwright/test';

const ADMIN_URL = process.env.ADMIN_URL || 'http://localhost:5173';
const API_URL = process.env.API_URL || 'http://localhost:50629/api';

const EDITOR_USER = { email: 'editor@test.com', password: 'admin123' };
const ADMIN_USER = { email: 'admin@test.com', password: 'admin123' };

test.describe('RBAC — Panel Administrativo', () => {

  test('Editor no puede ver gestion de usuarios (403)', async () => {
    const browser = await chromium.launch();
    const page = await browser.newPage();
    
    await page.goto(`${ADMIN_URL}/login`);
    await page.waitForLoadState('networkidle');
    
    await page.fill('input[type="email"]', EDITOR_USER.email);
    await page.fill('input[type="password"]', EDITOR_USER.password);
    await page.click('button[type="submit"]');
    await page.waitForURL(/\/$/, { timeout: 10000 });
    
    await page.goto(`${ADMIN_URL}/usuarios`);
    await page.waitForLoadState('networkidle');
    
    const bodyText = await page.textContent('body');
    const is403Error = bodyText?.includes('403') || bodyText?.includes('Error al cargar');
    
    expect(is403Error).toBeTruthy();
    await browser.close();
  });

  test('SuperAdmin puede ver gestion de usuarios', async () => {
    const browser = await chromium.launch();
    const page = await browser.newPage();
    
    await page.goto(`${ADMIN_URL}/login`);
    await page.waitForLoadState('networkidle');
    
    await page.fill('input[type="email"]', ADMIN_USER.email);
    await page.fill('input[type="password"]', ADMIN_USER.password);
    await page.click('button[type="submit"]');
    
    await expect(page).not.toHaveURL(/\/login$/, { timeout: 10000 });
    await page.waitForURL(/\/$/, { timeout: 10000 });
    
    await page.goto(`${ADMIN_URL}/usuarios`);
    await page.waitForLoadState('networkidle');
    
    const currentUrl = page.url();
    expect(currentUrl).toContain('/usuarios');
    
    await browser.close();
  });

  test('API endpoints funcionan correctamente', async ({ request }) => {
    const response = await request.get(`${API_URL}/atractivos`);
    expect(response.ok()).toBeTruthy();
    
    const data = await response.json();
    expect(data).toHaveProperty('items');
  });
});
