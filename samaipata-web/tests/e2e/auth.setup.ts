import { test as setup, expect } from '@playwright/test';

const ADMIN_URL = process.env.ADMIN_URL || 'http://localhost:5173';
const editorEmail = process.env.EDITOR_TEST_EMAIL || 'editor@test.com';
const editorPassword = process.env.EDITOR_TEST_PASSWORD || 'admin123';
const adminEmail = process.env.ADMIN_TEST_EMAIL || 'admin@test.com';
const adminPassword = process.env.ADMIN_TEST_PASSWORD || 'admin123';

setup('authenticate as editor', async ({ page }) => {
  // Navigate to admin login page
  await page.goto(`${ADMIN_URL}/login`);
  
  // Wait for the login form to be visible
  await expect(page.locator('input[type="email"]')).toBeVisible();
  await expect(page.locator('input[type="password"]')).toBeVisible();
  
  // Fill in credentials
  await page.fill('input[type="email"]', editorEmail);
  await page.fill('input[type="password"]', editorPassword);
  
  // Submit the form
  await page.click('button[type="submit"]');
  
  // Wait for navigation away from login page (successful login)
  await page.waitForURL(/\/(?!login).*/, { timeout: 10000 });
  
  // Wait for dashboard to fully load
  await page.waitForLoadState('networkidle');
  await page.waitForTimeout(1000);
  
  // Save the authenticated state for the admin origin
  await page.context().storageState({ path: 'playwright/.auth/editor.json' });
});

setup('authenticate as admin', async ({ page }) => {
  // Navigate to admin login page
  await page.goto(`${ADMIN_URL}/login`);
  
  // Wait for the login form to be visible
  await expect(page.locator('input[type="email"]')).toBeVisible();
  await expect(page.locator('input[type="password"]')).toBeVisible();
  
  // Fill in credentials
  await page.fill('input[type="email"]', adminEmail);
  await page.fill('input[type="password"]', adminPassword);
  
  // Submit the form
  await page.click('button[type="submit"]');
  
  // Wait for navigation away from login page (successful login)
  await page.waitForURL(/\/(?!login).*/, { timeout: 10000 });
  
  // Wait for dashboard to fully load
  await page.waitForLoadState('networkidle');
  await page.waitForTimeout(1000);
  
  // Save the authenticated state for the admin origin
  await page.context().storageState({ path: 'playwright/.auth/admin.json' });
});