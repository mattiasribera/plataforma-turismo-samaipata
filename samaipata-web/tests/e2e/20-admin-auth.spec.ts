import { test, expect, chromium } from '@playwright/test';

const ADMIN_URL = process.env.ADMIN_URL || 'http://localhost:5173';
const ADMIN_USER = { email: 'admin@test.com', password: 'admin123' };

test.describe('Admin Authentication', () => {
  
  test('Login page loads with form elements', async () => {
    const browser = await chromium.launch();
    const page = await browser.newPage();
    await page.goto(`${ADMIN_URL}/login`);
    await page.waitForLoadState('networkidle');
    
    await expect(page.locator('input[type="email"]')).toBeVisible();
    await expect(page.locator('input[type="password"]')).toBeVisible();
    await expect(page.locator('button[type="submit"]')).toBeVisible();
    
    await browser.close();
  });

  test('Form validation works on empty submit', async () => {
    const browser = await chromium.launch();
    const page = await browser.newPage();
    await page.goto(`${ADMIN_URL}/login`);
    await page.waitForLoadState('networkidle');
    
    await page.click('button[type="submit"]');
    await page.waitForTimeout(1000);
    
    const url = page.url();
    expect(url).toContain('/login');
    
    await browser.close();
  });

  test('Wrong credentials stay on login page', async () => {
    const browser = await chromium.launch();
    const page = await browser.newPage();
    await page.goto(`${ADMIN_URL}/login`);
    await page.waitForLoadState('networkidle');
    
    await page.fill('input[type="email"]', 'wrong@test.com');
    await page.fill('input[type="password"]', 'wrongpassword');
    await page.click('button[type="submit"]');
    await page.waitForTimeout(2000);
    
    const url = page.url();
    expect(url).toContain('/login');
    
    await browser.close();
  });

  test('Successful login redirects to dashboard', async () => {
    const browser = await chromium.launch();
    const page = await browser.newPage();
    await page.goto(`${ADMIN_URL}/login`);
    await page.waitForLoadState('networkidle');
    
    await page.fill('input[type="email"]', ADMIN_USER.email);
    await page.fill('input[type="password"]', ADMIN_USER.password);
    await page.click('button[type="submit"]');
    
    await expect(page).not.toHaveURL(/\/login$/, { timeout: 10000 });
    
    await browser.close();
  });

  test('Dashboard loads with content after login', async () => {
    const browser = await chromium.launch();
    const page = await browser.newPage();
    await page.goto(`${ADMIN_URL}/login`);
    await page.waitForLoadState('networkidle');
    
    await page.fill('input[type="email"]', ADMIN_USER.email);
    await page.fill('input[type="password"]', ADMIN_USER.password);
    await page.click('button[type="submit"]');
    
    await page.waitForURL(/\/$/, { timeout: 10000 });
    await page.waitForLoadState('networkidle');
    
    const bodyText = await page.textContent('body');
    expect(bodyText?.length ?? 0).toBeGreaterThan(10);
    
    await browser.close();
  });
});
